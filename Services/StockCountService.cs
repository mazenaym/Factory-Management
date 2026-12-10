using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Services;

// TASK-053: physical stock take (CNT).
// Draft: lines snapshot every batch with stock (SystemKg, unit cost, last movement id). Counts are saved progressively.
// Post: every counted batch must be unchanged since its snapshot (movement ledger), then each non-zero difference becomes
// an adjustment movement on one MaterialDocument (Kind StockCount, same number) and one journal entry.
// Cancel: explicit reversing movements, allowed only while no later movement touched the affected batches.
public class StockCountService(ApplicationDbContext db, PostingService posting, InventoryService stock, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateStockCountViewModel f) => posting.Idempotent(f.RequestKey, "StockCountCreate", new { f.Date, f.ItemId, f.Stage, f.Notes }, async () =>
    {
        Rules.Require(f.Date != default && f.Date <= BusinessClock.Today, "تاريخ الجرد مطلوب ولا يكون في المستقبل");
        Rules.Require((f.Notes?.Length ?? 0) <= 1000, "الملاحظات بحد أقصى 1000 حرف");
        Rules.Require(f.Stage == null || Enum.IsDefined(f.Stage.Value), "مرحلة غير صحيحة");
        Rules.Require(f.ItemId == null || await db.Items.AnyAsync(x => x.Id == f.ItemId), "المادة غير موجودة");
        var batches = await db.Batches.AsNoTracking()
            .Where(x => x.AvailableKg > 0 && x.Date <= f.Date && (f.ItemId == null || x.ItemId == f.ItemId) && (f.Stage == null || x.Item.Stage == f.Stage))
            .OrderBy(x => x.Item.Name).ThenBy(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.AvailableKg, x.RemainingCost, Last = db.Set<InventoryTransaction>().Where(t => t.BatchId == x.Id).Max(t => (int?)t.Id) ?? 0 })
            .ToListAsync();
        Rules.Require(batches.Count > 0, "لا توجد دفعات بها رصيد ضمن نطاق الجرد المختار حتى تاريخ الجرد");
        var count = new StockCount
        {
            Number = await posting.Number("CNT", f.Date), RequestKey = f.RequestKey, Date = f.Date, Notes = f.Notes?.Trim() ?? "",
            ItemId = f.ItemId, Stage = f.Stage, Status = StockCountStatus.Draft
        };
        foreach (var b in batches)
            count.Lines.Add(new StockCountLine
            {
                BatchId = b.Id, SystemKg = b.AvailableKg, SnapshotMovementId = b.Last,
                SnapshotUnitCost = decimal.Round(b.RemainingCost / b.AvailableKg, 6, MidpointRounding.ToZero)
            });
        db.Add(count);
        await db.SaveChangesAsync();
        return count.Id;
    });

    // Saves counted quantities and reasons (draft progress). Only the submitted lines change.
    public Task<int> Save(SaveStockCountViewModel f) => posting.Atomic(async () =>
    {
        var count = await db.Set<StockCount>().SingleOrDefaultAsync(x => x.Id == f.Id) ?? throw new BusinessException("الجرد غير موجود");
        Rules.Require(count.Status == StockCountStatus.Draft, "لا يمكن تعديل جرد مرحّل أو ملغى");
        Rules.Require(f.Lines.Count <= 500, "عدد السطور كبير؛ احفظ على صفحات");
        Rules.Require(f.Lines.Select(x => x.LineId).Distinct().Count() == f.Lines.Count, "سطر مكرر في الحفظ");
        var ids = f.Lines.Select(x => x.LineId).ToList();
        var lines = await db.Set<StockCountLine>().Where(x => x.StockCountId == count.Id && ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        Rules.Require(lines.Count == f.Lines.Count, "سطر غير تابع لهذا الجرد. افتح أحدث نسخة.");
        foreach (var input in f.Lines)
        {
            Rules.Require(input.CountedKg == null || (input.CountedKg >= 0 && input.CountedKg <= 999999999 && decimal.Round(input.CountedKg.Value, 3) == input.CountedKg),
                "الكمية المعدودة يجب أن تكون صفراً أو أكثر وبحد أقصى ثلاث منازل عشرية");
            var reason = (input.Reason ?? "").Trim();
            Rules.Require(reason.Length <= 500, "سبب الفرق بحد أقصى 500 حرف");
            lines[input.LineId].CountedKg = input.CountedKg;
            lines[input.LineId].Reason = reason;
        }
        await db.SaveChangesAsync();
        return count.Id;
    });

    // Refreshes the snapshot of stale lines (or of one line) and clears their counted quantity so they are counted again.
    public Task<int> Recount(int id, int? lineId) => posting.Atomic(async () =>
    {
        var count = await db.Set<StockCount>().SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("الجرد غير موجود");
        Rules.Require(count.Status == StockCountStatus.Draft, "إعادة العد متاحة للمسودة فقط");
        var lines = await db.Set<StockCountLine>().Include(x => x.Batch).Where(x => x.StockCountId == id && (lineId == null || x.Id == lineId)).ToListAsync();
        Rules.Require(lines.Count > 0, "السطر غير موجود");
        var refreshed = 0;
        foreach (var l in lines)
        {
            var last = await db.Set<InventoryTransaction>().Where(t => t.BatchId == l.BatchId).MaxAsync(t => (int?)t.Id) ?? 0;
            if (lineId == null && last == l.SnapshotMovementId && l.Batch.AvailableKg == l.SystemKg) continue;
            l.SystemKg = l.Batch.AvailableKg;
            l.SnapshotMovementId = last;
            l.SnapshotUnitCost = l.Batch.AvailableKg > 0 ? decimal.Round(l.Batch.RemainingCost / l.Batch.AvailableKg, 6, MidpointRounding.ToZero) : 0;
            l.CountedKg = null;
            l.Reason = "";
            refreshed++;
        }
        await db.SaveChangesAsync();
        return refreshed;
    });

    // Lines whose batch moved after the snapshot (by the movement ledger; the cached balance is checked as well).
    public Task<List<int>> StaleLineIds(int id) => db.Set<StockCountLine>().AsNoTracking()
        .Where(l => l.StockCountId == id && (db.Set<InventoryTransaction>().Any(t => t.BatchId == l.BatchId && t.Id > l.SnapshotMovementId) || l.Batch.AvailableKg != l.SystemKg))
        .Select(l => l.Id).ToListAsync();

    public Task<int> Post(PostStockCountViewModel f) => posting.Idempotent(f.RequestKey, "StockCountPost", new { f.Id }, async () =>
    {
        var count = await db.Set<StockCount>().Include(x => x.Lines).ThenInclude(x => x.Batch).SingleOrDefaultAsync(x => x.Id == f.Id)
            ?? throw new BusinessException("الجرد غير موجود");
        Rules.Require(count.Status == StockCountStatus.Draft, "تم ترحيل هذا الجرد أو إلغاؤه بالفعل");
        Rules.Require(count.Date <= BusinessClock.Today, "تاريخ الجرد في المستقبل");
        await periods.Require(count.Date);
        var missing = count.Lines.Count(x => x.CountedKg == null);
        Rules.Require(missing == 0, $"لم يتم إدخال الكمية المعدودة لعدد {missing} سطر. أكمل العد (اكتب صفراً للدفعة غير الموجودة) ثم رحّل.");
        var stale = await StaleLineIds(count.Id);
        if (stale.Count > 0)
        {
            var names = count.Lines.Where(x => stale.Contains(x.Id)).Select(x => x.Batch.Number).Take(10);
            throw new BusinessException($"حدثت حركة على الدفعات التالية بعد لقطة الجرد: {string.Join("، ", names)}{(stale.Count > 10 ? " …" : "")}. أعد عدّها (زر «إعادة العد للسطور المتغيرة») ثم رحّل الجرد.");
        }
        var noReason = count.Lines.Where(x => x.CountedKg != x.SystemKg && string.IsNullOrWhiteSpace(x.Reason)).Select(x => x.Batch.Number).Take(10).ToList();
        Rules.Require(noReason.Count == 0, $"اكتب سبب الفرق للدفعات: {string.Join("، ", noReason)}");
        var differences = count.Lines.Where(x => x.CountedKg != x.SystemKg).OrderBy(x => x.Id).ToList();
        var document = new MaterialDocument
        {
            Kind = DocumentKind.StockCount, Status = DocumentStatus.Finalized, RequestKey = f.RequestKey, Number = count.Number, Date = count.Date,
            InputKg = differences.Where(x => x.CountedKg < x.SystemKg).Sum(x => x.SystemKg - x.CountedKg!.Value),
            OutputKg = differences.Where(x => x.CountedKg > x.SystemKg).Sum(x => x.CountedKg!.Value - x.SystemKg),
            Notes = ("جرد " + count.Number + " " + count.Notes).Trim()
        };
        db.Add(document);
        await db.SaveChangesAsync();
        foreach (var line in differences)
            line.PostedCost = stock.Adjust(line.Batch, line.CountedKg!.Value - line.SystemKg, document);
        count.Status = StockCountStatus.Posted;
        count.Document = document;
        count.PostedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await journal.PostDocument(document);
        return count.Id;
    });

    public Task<int> Cancel(int id, string reason) => posting.Atomic(async () =>
    {
        reason = (reason ?? "").Trim();
        Rules.Require(reason.Length > 0 && reason.Length <= 1000, "سبب الإلغاء مطلوب (حتى 1000 حرف)");
        var count = await db.Set<StockCount>().Include(x => x.Document).SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("الجرد غير موجود");
        Rules.Require(count.Status == StockCountStatus.Posted && count.Document != null, "يمكن إلغاء الجرد المرحّل فقط");
        await periods.RequireOriginal(count.Date, "الجرد " + count.Number);
        await periods.Require(BusinessClock.Today);
        await stock.ReverseMovements(count.Document!);
        count.Document!.Status = DocumentStatus.Cancelled;
        count.Document.CancellationReason = reason;
        count.Status = StockCountStatus.Cancelled;
        count.CancellationReason = reason;
        await db.SaveChangesAsync();
        await journal.ReverseDocument(count.Document, BusinessClock.Today, reason);
        return id;
    });

    // ---------------------------------------------------------------- reads

    public async Task<List<StockCountListRow>> List(StockCountStatus? status, int page)
    {
        var rows = await db.Set<StockCount>().AsNoTracking().Where(x => status == null || x.Status == status)
            .OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(50)
            .Select(x => new
            {
                x.Id, x.Number, x.Date, x.Status, ItemName = x.Item != null ? x.Item.Name : null, x.Stage,
                Lines = x.Lines.Count, Counted = x.Lines.Count(l => l.CountedKg != null), Differences = x.Lines.Count(l => l.CountedKg != null && l.CountedKg != l.SystemKg)
            }).ToListAsync();
        return rows.Select(x => new StockCountListRow
        {
            Id = x.Id, Number = x.Number, Date = x.Date, Status = x.Status, Lines = x.Lines, Counted = x.Counted, Differences = x.Differences,
            Scope = (x.ItemName ?? "كل المواد") + (x.Stage != null ? " · " + Labels.Name(x.Stage) : "")
        }).ToList();
    }

    public async Task<StockCountDetailsViewModel?> Details(int id, string? q, int page)
    {
        var count = await db.Set<StockCount>().AsNoTracking().Include(x => x.Item).Include(x => x.Document).SingleOrDefaultAsync(x => x.Id == id);
        if (count == null) return null;
        page = Math.Max(1, page);
        var all = db.Set<StockCountLine>().AsNoTracking().Where(x => x.StockCountId == id);
        var stale = count.Status == StockCountStatus.Draft ? (await StaleLineIds(id)).ToHashSet() : [];
        var totals = await all.Select(x => new { x.CountedKg, x.SystemKg, x.DifferenceKg, x.SnapshotUnitCost, x.PostedCost }).ToListAsync();
        var filtered = string.IsNullOrWhiteSpace(q) ? all : all.Where(x => x.Batch.Item.Name.Contains(q) || x.Batch.Item.Code.Contains(q) || x.Batch.Number.Contains(q));
        var lines = await filtered.OrderBy(x => x.Batch.Item.Name).ThenBy(x => x.Id).Skip((page - 1) * 50).Take(51)
            .Select(x => new StockCountLineRow
            {
                LineId = x.Id, BatchId = x.BatchId, BatchNumber = x.Batch.Number, ItemCode = x.Batch.Item.Code, ItemName = x.Batch.Item.Name, Stage = x.Batch.Item.Stage,
                SystemKg = x.SystemKg, CountedKg = x.CountedKg, DifferenceKg = x.DifferenceKg, Reason = x.Reason, SnapshotUnitCost = x.SnapshotUnitCost, PostedCost = x.PostedCost
            }).ToListAsync();
        foreach (var l in lines) l.Stale = stale.Contains(l.LineId);
        decimal Value(decimal diff, decimal unit, decimal posted) => count.Status == StockCountStatus.Draft ? Rules.Money(diff * unit) : posted;
        return new StockCountDetailsViewModel
        {
            Count = count, Query = q, Page = page, HasNext = lines.Count > 50, Lines = lines.Take(50).ToList(),
            TotalLines = totals.Count, CountedLines = totals.Count(x => x.CountedKg != null), StaleLines = stale.Count,
            LossKg = -totals.Where(x => x.DifferenceKg < 0).Sum(x => x.DifferenceKg!.Value),
            GainKg = totals.Where(x => x.DifferenceKg > 0).Sum(x => x.DifferenceKg!.Value),
            LossValue = -totals.Where(x => x.DifferenceKg < 0).Sum(x => Value(x.DifferenceKg!.Value, x.SnapshotUnitCost, x.PostedCost)),
            GainValue = totals.Where(x => x.DifferenceKg > 0).Sum(x => Value(x.DifferenceKg!.Value, x.SnapshotUnitCost, x.PostedCost))
        };
    }

    public async Task<VarianceReportViewModel> Variance(DateOnly? from, DateOnly? to, int? itemId, int page)
    {
        var today = BusinessClock.Today;
        var model = new VarianceReportViewModel { From = from ?? new DateOnly(today.Year, today.Month, 1), To = to ?? today, ItemId = itemId, Page = Math.Max(1, page) };
        Rules.Require(model.From <= model.To, "تاريخ البداية يجب ألا يتجاوز تاريخ النهاية");
        model.Items = await db.Items.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var query = db.Set<StockCountLine>().AsNoTracking()
            .Where(x => x.StockCount.Status == StockCountStatus.Posted && x.StockCount.Date >= model.From && x.StockCount.Date <= model.To
                && x.CountedKg != null && x.CountedKg != x.SystemKg && (itemId == null || x.Batch.ItemId == itemId));
        var sums = await query.GroupBy(x => 1).Select(g => new
        {
            LossKg = g.Where(x => x.DifferenceKg < 0).Sum(x => -x.DifferenceKg) ?? 0, GainKg = g.Where(x => x.DifferenceKg > 0).Sum(x => x.DifferenceKg) ?? 0,
            LossValue = g.Where(x => x.PostedCost < 0).Sum(x => -x.PostedCost), GainValue = g.Where(x => x.PostedCost > 0).Sum(x => x.PostedCost)
        }).SingleOrDefaultAsync();
        if (sums != null) (model.LossKg, model.GainKg, model.LossValue, model.GainValue) = (sums.LossKg, sums.GainKg, sums.LossValue, sums.GainValue);
        var rows = await query.OrderByDescending(x => x.StockCount.Date).ThenBy(x => x.StockCountId).ThenBy(x => x.Id).Skip((model.Page - 1) * 50).Take(51)
            .Select(x => new VarianceReportRow
            {
                CountId = x.StockCountId, CountNumber = x.StockCount.Number, Date = x.StockCount.Date, BatchNumber = x.Batch.Number, ItemName = x.Batch.Item.Name,
                SystemKg = x.SystemKg, CountedKg = x.CountedKg!.Value, DifferenceKg = x.DifferenceKg!.Value, Value = x.PostedCost, Reason = x.Reason
            }).ToListAsync();
        model.HasNext = rows.Count > 50;
        model.Rows = rows.Take(50).ToList();
        return model;
    }
}
