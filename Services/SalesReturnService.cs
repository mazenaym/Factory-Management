using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Returns;

namespace PlasticFactoryManagement.Services;

// TASK-055 sales return (credit note, SRT) against a finalized sale; may be partial and repeated.
// Good goods return to the ORIGINAL batches at the unit costs saved in SalesBatchAllocation; damaged goods add no stock
// and their saved cost becomes a loss. When a line used several batches the returned KG reverses the allocations LIFO
// (last allocation first), mirroring the FIFO order the sale consumed them in. BatchLineage / BatchOrigin are unchanged.
public class SalesReturnService(ApplicationDbContext db, PostingService posting, InventoryService stock, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateReturnViewModel f) => posting.Idempotent(f.RequestKey, "SalesReturn", ReturnPosting.Fingerprint(f), async () =>
    {
        var check = await ReturnPosting.Validate(db, periods, f, DocumentKind.Sale);
        var original = check.Original;
        var d = new MaterialDocument
        {
            Kind = DocumentKind.SaleReturn, Status = DocumentStatus.Finalized, Date = f.Date, PartyId = original.PartyId, RequestKey = f.RequestKey,
            Number = await posting.Number("SRT", f.Date), Notes = "مرتجع عن " + original.Number + " — " + Labels.Returns(f.Reason) + ": " + check.ReasonText
        };
        db.Add(d);
        var allocationIds = check.Lines.SelectMany(x => x.Line.Allocations).Select(x => x.Id).ToList();
        var used = (await db.Set<ReturnAllocation>().AsNoTracking()
                .Where(x => x.SalesAllocationId != null && allocationIds.Contains(x.SalesAllocationId.Value) && x.ReturnLine.DocumentLine.Document.Status == DocumentStatus.Finalized)
                .GroupBy(x => x.SalesAllocationId!.Value).Select(g => new { g.Key, Quantity = g.Sum(x => x.Quantity), Cost = g.Sum(x => x.Cost) }).ToListAsync())
            .ToDictionary(x => x.Key);
        foreach (var (line, input, remaining, remainingTotal) in check.Lines)
        {
            var (unit, total) = ReturnPosting.Value(line, input.Quantity, remaining, remainingTotal);
            var returnLine = new MaterialDocumentLine { Document = d, ItemId = line.ItemId, Quantity = input.Quantity, UnitPrice = unit, Total = total };
            d.Lines.Add(returnLine);
            d.InputKg += input.Quantity;
            d.Total += total;
            var evidence = new DocumentReturnLine { DocumentLine = returnLine, OriginalLineId = line.Id, Condition = input.Condition, Note = (input.Note ?? "").Trim() };
            db.Add(evidence);
            var left = input.Quantity;
            foreach (var a in line.Allocations.OrderByDescending(x => x.Id))
            {
                var done = used.GetValueOrDefault(a.Id);
                var available = a.Quantity - (done?.Quantity ?? 0);
                var take = Math.Min(left, available);
                if (take <= 0) continue;
                var openCost = a.Cost - (done?.Cost ?? 0);
                var cost = take == available ? openCost : Math.Min(openCost, decimal.Round(a.UnitCost * take, 6, MidpointRounding.ToZero));
                if (input.Condition == ReturnCondition.Good)
                    stock.Restore(await db.Batches.SingleAsync(x => x.Id == a.BatchId), take, cost, d);
                evidence.Allocations.Add(new ReturnAllocation { SalesAllocationId = a.Id, BatchId = a.BatchId, Quantity = take, Cost = cost });
                evidence.Cost += cost;
                left -= take;
                if (left == 0) break;
            }
            Rules.Require(left == 0, $"تخصيصات البيع للبند «{line.Item.Name}» لا تغطي الكمية المرتجعة؛ راجع سجل البيع.");
        }
        db.Add(new LedgerEntry { PartyId = original.PartyId!.Value, Document = d, Date = f.Date, Amount = -d.Total, Description = "مرتجع مبيعات " + d.Number + " عن " + original.Number });
        var refund = await ReturnPosting.Refund(db, treasury, f, d, customer: true);
        db.Add(new DocumentReturn
        {
            Document = d, OriginalDocumentId = original.Id, Reason = f.Reason, ReasonText = check.ReasonText,
            RefundAmount = refund == null ? 0 : f.RefundAmount, RefundCashAccountId = refund?.CashAccount.Id, RefundTransaction = refund
        });
        await db.SaveChangesAsync();
        await journal.PostDocument(d);
        return d.Id;
    });

    public Task<int> Cancel(int id, string? reason, string? version) =>
        posting.Atomic(() => ReturnPosting.Cancel(db, stock, treasury, journal, periods, id, reason, version, DocumentKind.SaleReturn));
}
