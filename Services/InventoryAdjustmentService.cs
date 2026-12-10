using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Services;

// TASK-053: manual inventory adjustment of one batch (ADJ). Same costing as stock counts: a loss consumes KG with
// proportional RemainingCost (the final consumption takes the residual); a gain adds KG at the batch's current unit cost.
// Never allows negative stock. Posted through a MaterialDocument (Kind InventoryAdjustment) and one journal entry.
public class InventoryAdjustmentService(ApplicationDbContext db, PostingService posting, InventoryService stock, JournalPostingService journal, PeriodGuard periods)
{
    private static readonly AdjustmentReason[] LossOnly = [AdjustmentReason.Loss, AdjustmentReason.Theft, AdjustmentReason.Damage, AdjustmentReason.Evaporation];

    public Task<int> Create(CreateInventoryAdjustmentViewModel f) => posting.Idempotent(f.RequestKey, "InventoryAdjustment", new
    {
        f.Date, f.BatchId, Kg = f.Kg.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Reason, f.ReasonText
    }, async () =>
    {
        Rules.Require(f.Kg != 0, "كمية التسوية مطلوبة: موجبة للزيادة وسالبة للعجز");
        Rules.Weight(Math.Abs(f.Kg));
        Rules.Require(Enum.IsDefined(f.Reason), "اختر سبب التسوية");
        Rules.Require(!LossOnly.Contains(f.Reason) || f.Kg < 0, $"السبب «{Labels.Stock(f.Reason)}» يعني عجزاً؛ اكتب الكمية بالسالب");
        Rules.Require(f.Reason != AdjustmentReason.Found || f.Kg > 0, "السبب «زيادة / عثور» يعني كمية موجبة");
        var text = (f.ReasonText ?? "").Trim();
        Rules.Require(text.Length > 0 && text.Length <= 1000, "اكتب شرح سبب التسوية (حتى 1000 حرف)");
        Rules.Require(f.Date != default && f.Date <= BusinessClock.Today, "تاريخ التسوية مطلوب ولا يكون في المستقبل");
        await periods.Require(f.Date);
        var batch = await db.Batches.Include(x => x.Item).SingleOrDefaultAsync(x => x.Id == f.BatchId) ?? throw new BusinessException("الدفعة غير موجودة");
        var number = await posting.Number("ADJ", f.Date);
        var document = new MaterialDocument
        {
            Kind = DocumentKind.InventoryAdjustment, Status = DocumentStatus.Finalized, RequestKey = f.RequestKey, Number = number, Date = f.Date,
            InputKg = f.Kg < 0 ? -f.Kg : 0, OutputKg = f.Kg > 0 ? f.Kg : 0, Notes = Labels.Stock(f.Reason) + ": " + text
        };
        db.Add(document);
        await db.SaveChangesAsync();
        var cost = stock.Adjust(batch, f.Kg, document);
        var adjustment = new InventoryAdjustment
        {
            Number = number, RequestKey = f.RequestKey, Date = f.Date, Batch = batch, Kg = f.Kg, Cost = cost, Reason = f.Reason, ReasonText = text, Document = document
        };
        db.Add(adjustment);
        await db.SaveChangesAsync();
        await journal.PostDocument(document);
        return adjustment.Id;
    });

    public Task<int> Cancel(int id, string reason) => posting.Atomic(async () =>
    {
        reason = (reason ?? "").Trim();
        Rules.Require(reason.Length > 0 && reason.Length <= 1000, "سبب الإلغاء مطلوب (حتى 1000 حرف)");
        var a = await db.Set<InventoryAdjustment>().Include(x => x.Document).SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("التسوية غير موجودة");
        Rules.Require(a.Status == DocumentStatus.Finalized, "التسوية ملغاة بالفعل");
        await periods.RequireOriginal(a.Date, "التسوية " + a.Number);
        await periods.Require(BusinessClock.Today);
        await stock.ReverseMovements(a.Document);
        a.Document.Status = DocumentStatus.Cancelled;
        a.Document.CancellationReason = reason;
        a.Status = DocumentStatus.Cancelled;
        a.CancellationReason = reason;
        await db.SaveChangesAsync();
        await journal.ReverseDocument(a.Document, BusinessClock.Today, reason);
        return id;
    });

    private IQueryable<AdjustmentRow> Rows() => db.Set<InventoryAdjustment>().AsNoTracking().Select(x => new AdjustmentRow
    {
        Id = x.Id, Number = x.Number, Date = x.Date, BatchId = x.BatchId, BatchNumber = x.Batch.Number, ItemName = x.Batch.Item.Name,
        Kg = x.Kg, Cost = x.Cost, Reason = x.Reason, ReasonText = x.ReasonText, Status = x.Status, CancellationReason = x.CancellationReason, DocumentId = x.DocumentId
    });

    public Task<AdjustmentRow?> Details(int id) => Rows().SingleOrDefaultAsync(x => x.Id == id);

    public async Task<(List<AdjustmentRow> Rows, bool HasNext)> List(string? q, int page)
    {
        var rows = await Rows().Where(x => q == null || x.Number.Contains(q) || x.ItemName.Contains(q) || x.BatchNumber.Contains(q))
            .OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(51).ToListAsync();
        return (rows.Take(50).ToList(), rows.Count > 50);
    }

    // Shrinkage report: finalized adjustments by reason in the period, plus posted stock-count differences.
    public async Task<ShrinkageReportViewModel> Shrinkage(DateOnly? from, DateOnly? to, AdjustmentReason? reason, int page)
    {
        var today = BusinessClock.Today;
        var m = new ShrinkageReportViewModel { From = from ?? new DateOnly(today.Year, today.Month, 1), To = to ?? today, Reason = reason, Page = Math.Max(1, page) };
        Rules.Require(m.From <= m.To, "تاريخ البداية يجب ألا يتجاوز تاريخ النهاية");
        Rules.Require(reason == null || Enum.IsDefined(reason.Value), "سبب غير صحيح");
        var query = Rows().Where(x => x.Status == DocumentStatus.Finalized && x.Date >= m.From && x.Date <= m.To && (reason == null || x.Reason == reason));
        var byReason = await query.GroupBy(x => x.Reason).Select(g => new { g.Key, Count = g.Count(), Kg = g.Sum(x => x.Kg), Value = g.Sum(x => x.Cost) }).ToListAsync();
        m.Totals = byReason.OrderBy(x => x.Key).Select(x => new ShrinkageReasonTotal { Label = Labels.Stock(x.Key), Count = x.Count, Kg = x.Kg, Value = x.Value }).ToList();
        if (reason == null)
        {
            var counted = await db.Set<StockCountLine>().AsNoTracking()
                .Where(x => x.StockCount.Status == StockCountStatus.Posted && x.StockCount.Date >= m.From && x.StockCount.Date <= m.To && x.CountedKg != x.SystemKg)
                .GroupBy(x => 1).Select(g => new { Count = g.Count(), Kg = g.Sum(x => x.DifferenceKg) ?? 0, Value = g.Sum(x => x.PostedCost) }).SingleOrDefaultAsync();
            if (counted != null) m.Totals.Add(new ShrinkageReasonTotal { Label = "فروق الجرد المرحّلة", Count = counted.Count, Kg = counted.Kg, Value = counted.Value });
        }
        var rows = await query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).Skip((m.Page - 1) * 50).Take(51).ToListAsync();
        m.HasNext = rows.Count > 50;
        m.Rows = rows.Take(50).ToList();
        return m;
    }
}
