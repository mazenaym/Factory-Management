using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Returns;

namespace PlasticFactoryManagement.Services;

// TASK-055 read side of sales / purchase returns: registers, details, the create form's limits, returned quantities on the
// original document and the returns report. Finance screens only (values and costs).
public class ReturnReadService(ApplicationDbContext db, TreasuryService treasury)
{
    public static DocumentKind OriginalOf(DocumentKind returnKind) => returnKind == DocumentKind.SaleReturn ? DocumentKind.Sale : DocumentKind.Purchase;
    public static DocumentKind ReturnOf(DocumentKind originalKind) => originalKind == DocumentKind.Sale ? DocumentKind.SaleReturn : DocumentKind.PurchaseReturn;

    private IQueryable<ReturnRow> Rows(DocumentKind kind) => db.Set<DocumentReturn>().AsNoTracking().Where(x => x.Document.Kind == kind).Select(x => new ReturnRow
    {
        Id = x.DocumentId, Number = x.Document.Number, Date = x.Document.Date, Kind = x.Document.Kind, Status = x.Document.Status,
        PartyId = x.Document.PartyId ?? 0, PartyName = x.Document.Party!.Name, OriginalId = x.OriginalDocumentId, OriginalNumber = x.OriginalDocument.Number,
        Kg = x.Document.InputKg + x.Document.OutputKg, Total = x.Document.Total,
        Cost = db.Set<DocumentReturnLine>().Where(l => l.DocumentLine.DocumentId == x.DocumentId).Sum(l => (decimal?)l.Cost) ?? 0,
        RefundAmount = x.RefundAmount, Reason = x.Reason, ReasonText = x.ReasonText
    });

    public async Task<(List<ReturnRow> Rows, bool HasNext)> List(DocumentKind kind, string? q, DateOnly? from, DateOnly? to, int page)
    {
        var query = Rows(kind);
        if (from.HasValue) query = query.Where(x => x.Date >= from);
        if (to.HasValue) query = query.Where(x => x.Date <= to);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Number.Contains(q) || x.OriginalNumber.Contains(q) || x.PartyName.Contains(q));
        var rows = await query.OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(51).ToListAsync();
        return (rows.Take(50).ToList(), rows.Count > 50);
    }

    public async Task<ReturnDetailsViewModel?> Details(int id, DocumentKind kind)
    {
        var header = await Rows(kind).SingleOrDefaultAsync(x => x.Id == id);
        if (header == null) return null;
        var r = await db.Set<DocumentReturn>().AsNoTracking().Include(x => x.RefundCashAccount).SingleAsync(x => x.DocumentId == id);
        var document = await db.Documents.AsNoTracking().Include(x => x.Party).SingleAsync(x => x.Id == id);
        var lines = await db.Set<DocumentReturnLine>().AsNoTracking().Where(x => x.DocumentLine.DocumentId == id).OrderBy(x => x.DocumentLineId)
            .Select(x => new ReturnLineRow
            {
                OriginalLineId = x.OriginalLineId, ItemName = x.DocumentLine.Item.Name, Quantity = x.DocumentLine.Quantity, UnitPrice = x.DocumentLine.UnitPrice,
                Total = x.DocumentLine.Total, Cost = x.Cost, Condition = x.Condition, Note = x.Note,
                Allocations = x.Allocations.OrderBy(a => a.Id).Select(a => new ReturnAllocationRow(a.BatchId, a.Batch.Number, a.Quantity, a.Cost)).ToList()
            }).ToListAsync();
        return new ReturnDetailsViewModel { Header = header, Document = document, Lines = lines, RefundAccountName = r.RefundCashAccount?.Name, Version = Convert.ToBase64String(r.Version) };
    }

    // Returned quantities and the returns registered against one sale / purchase.
    public async Task<OriginalReturnsViewModel> ForOriginal(MaterialDocument original)
    {
        var kind = ReturnOf(original.Kind);
        var returned = await ReturnPosting.Returned(db, original.Lines.Select(x => x.Id));
        return new OriginalReturnsViewModel
        {
            ReturnKind = kind, OriginalId = original.Id,
            CanReturn = original.Status == DocumentStatus.Finalized && original.Lines.Any(l => l.Quantity > returned.GetValueOrDefault(l.Id).Quantity),
            ReturnedByLine = returned.ToDictionary(x => x.Key, x => x.Value.Quantity),
            Returns = await Rows(kind).Where(x => x.OriginalId == original.Id).OrderBy(x => x.Id).ToListAsync()
        };
    }

    // Prefilled create form: every original line with its remaining returnable KG (purchases also capped by the batch stock).
    public async Task<ReturnFormViewModel?> Form(int originalId, DocumentKind originalKind, CreateReturnViewModel? input = null)
    {
        var original = await db.Documents.AsNoTracking().Include(x => x.Party).Include(x => x.Lines).ThenInclude(x => x.Item)
            .SingleOrDefaultAsync(x => x.Id == originalId && x.Kind == originalKind);
        if (original == null) return null;
        var returned = await ReturnPosting.Returned(db, original.Lines.Select(x => x.Id));
        var lineIds = original.Lines.Select(x => x.Id).ToList();
        var batches = originalKind == DocumentKind.Purchase
            ? await db.Batches.AsNoTracking().Where(x => lineIds.Contains(x.DocumentLineId)).ToDictionaryAsync(x => x.DocumentLineId)
            : [];
        var lines = original.Lines.OrderBy(x => x.Id).Select(l => new ReturnableLineViewModel
        {
            LineId = l.Id, ItemName = l.Item.Name, Quantity = l.Quantity, Returned = returned.GetValueOrDefault(l.Id).Quantity,
            NetUnitPrice = decimal.Round(l.Total / l.Quantity, 6, MidpointRounding.AwayFromZero),
            BatchId = batches.GetValueOrDefault(l.Id)?.Id, BatchNumber = batches.GetValueOrDefault(l.Id)?.Number, BatchAvailableKg = batches.GetValueOrDefault(l.Id)?.AvailableKg
        }).ToList();
        input ??= new CreateReturnViewModel { OriginalDocumentId = original.Id };
        if (input.Lines.Count == 0)
            input.Lines = lines.Select(x => new ReturnLineInput { OriginalLineId = x.LineId }).ToList();
        return new ReturnFormViewModel
        {
            Original = original, Lines = lines, Input = input, Accounts = await treasury.ActiveAccounts(),
            PartyBalance = await db.Set<LedgerEntry>().Where(x => x.PartyId == original.PartyId).SumAsync(x => (decimal?)x.Amount) ?? 0
        };
    }

    // Returns report by period, party, item and reason. Sales returns compare to finalized sales of the same filter.
    public async Task<ReturnsReportViewModel> Report(DocumentKind kind, DateOnly? from, DateOnly? to, int? partyId, int? itemId, ReturnReason? reason, int page)
    {
        var today = BusinessClock.Today;
        var m = new ReturnsReportViewModel { Kind = kind, From = from ?? new DateOnly(today.Year, today.Month, 1), To = to ?? today, PartyId = partyId, ItemId = itemId, Reason = reason, Page = Math.Max(1, page) };
        Rules.Require(m.From <= m.To, "تاريخ البداية يجب ألا يتجاوز تاريخ النهاية");
        Rules.Require(reason == null || Enum.IsDefined(reason.Value), "سبب غير صحيح");
        var originalKind = OriginalOf(kind);
        var partyKind = kind == DocumentKind.SaleReturn ? PartyKind.Customer : PartyKind.Supplier;
        var lines = db.Set<DocumentReturnLine>().AsNoTracking().Where(x => x.DocumentLine.Document.Kind == kind && x.DocumentLine.Document.Status == DocumentStatus.Finalized
            && x.DocumentLine.Document.Date >= m.From && x.DocumentLine.Document.Date <= m.To
            && (partyId == null || x.DocumentLine.Document.PartyId == partyId) && (itemId == null || x.DocumentLine.ItemId == itemId));
        var headers = db.Set<DocumentReturn>().AsNoTracking();
        if (reason != null)
            lines = lines.Where(x => headers.Any(h => h.DocumentId == x.DocumentLine.DocumentId && h.Reason == reason));
        var rows = lines.Select(x => new ReturnReportRow
        {
            ReturnId = x.DocumentLine.DocumentId, Number = x.DocumentLine.Document.Number, Date = x.DocumentLine.Document.Date, PartyName = x.DocumentLine.Document.Party!.Name,
            OriginalId = x.OriginalLine.DocumentId, OriginalNumber = x.OriginalLine.Document.Number, ItemName = x.DocumentLine.Item.Name,
            Quantity = x.DocumentLine.Quantity, Total = x.DocumentLine.Total, Cost = x.Cost, Condition = x.Condition,
            Reason = headers.Where(h => h.DocumentId == x.DocumentLine.DocumentId).Select(h => h.Reason).First()
        });
        var all = await rows.ToListAsync();
        m.ReturnedValue = all.Sum(x => x.Total);
        m.ReturnedKg = all.Sum(x => x.Quantity);
        m.ReturnedCost = all.Sum(x => x.Cost);
        m.DamagedCost = all.Where(x => x.Condition == ReturnCondition.Damaged).Sum(x => x.Cost);
        m.ByReason = all.GroupBy(x => x.Reason).OrderBy(x => x.Key).Select(g => (g.Key, g.Select(x => x.ReturnId).Distinct().Count(), g.Sum(x => x.Total))).ToList();
        var returnIds = all.Select(x => x.ReturnId).Distinct().ToList();
        m.RefundTotal = itemId == null ? await headers.Where(x => returnIds.Contains(x.DocumentId)).SumAsync(x => (decimal?)x.RefundAmount) ?? 0 : 0;
        m.OriginalValue = await db.Set<MaterialDocumentLine>().AsNoTracking().Where(x => x.Document.Kind == originalKind && x.Document.Status == DocumentStatus.Finalized
                && x.Document.Date >= m.From && x.Document.Date <= m.To && (partyId == null || x.Document.PartyId == partyId) && (itemId == null || x.ItemId == itemId))
            .SumAsync(x => (decimal?)x.Total) ?? 0;
        var paged = all.OrderByDescending(x => x.Date).ThenByDescending(x => x.ReturnId).Skip((m.Page - 1) * 50).Take(51).ToList();
        m.HasNext = paged.Count > 50;
        m.Rows = paged.Take(50).ToList();
        m.Parties = await db.Parties.AsNoTracking().Where(x => x.Kind == partyKind).OrderBy(x => x.Name).ToListAsync();
        m.Items = await db.Items.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        return m;
    }
}
