using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Returns;

namespace PlasticFactoryManagement.Services;

// TASK-055 purchase return (debit note, PRT) against a finalized purchase; may be partial and repeated.
// Goods leave the purchase line's own batch at the batch's proportional cost (InventoryService.Consume). Only what is still
// in that batch can be returned: KG already sorted, produced or sold cannot. The supplier is debited at the original NET
// price; the difference to the batch cost (rounding / later cost changes) goes to the purchase-returns account.
public class PurchaseReturnService(ApplicationDbContext db, PostingService posting, InventoryService stock, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateReturnViewModel f) => posting.Idempotent(f.RequestKey, "PurchaseReturn", ReturnPosting.Fingerprint(f), async () =>
    {
        var check = await ReturnPosting.Validate(db, periods, f, DocumentKind.Purchase);
        var original = check.Original;
        Rules.Require(check.Lines.All(x => x.Input.Condition == ReturnCondition.Good), "مرتجع الوارد يخرج من الدفعة بحالتها؛ اختر الحالة «سليم».");
        var d = new MaterialDocument
        {
            Kind = DocumentKind.PurchaseReturn, Status = DocumentStatus.Finalized, Date = f.Date, PartyId = original.PartyId, RequestKey = f.RequestKey,
            Number = await posting.Number("PRT", f.Date), Notes = "مرتجع عن " + original.Number + " — " + Labels.Returns(f.Reason) + ": " + check.ReasonText
        };
        db.Add(d);
        foreach (var (line, input, remaining, remainingTotal) in check.Lines)
        {
            var batch = await db.Batches.SingleAsync(x => x.DocumentLineId == line.Id);
            if (input.Quantity > batch.AvailableKg)
            {
                var moves = await db.Set<InventoryTransaction>().AsNoTracking().Where(x => x.BatchId == batch.Id && x.Quantity < 0 && !x.IsReversal && x.Document.Status == DocumentStatus.Finalized)
                    .OrderBy(x => x.Id).Select(x => new { x.Document.Number, x.Document.Kind, x.Quantity }).ToListAsync();
                var where = string.Join("، ", moves.GroupBy(x => (x.Number, x.Kind)).Take(6).Select(g => $"{Labels.Name(g.Key.Kind)} {g.Key.Number} ({-g.Sum(x => x.Quantity):0.###} كجم)"));
                throw new BusinessException($"البند «{line.Item.Name}»: المتبقي في الدفعة {batch.Number} هو {batch.AvailableKg:0.###} كجم فقط والمطلوب إرجاع {input.Quantity:0.###} كجم. "
                    + (where.Length > 0 ? "تحركت الكميات إلى: " + where + ". " : "") + "لا يمكن إرجاع كميات تم فرزها أو تصنيعها أو بيعها.");
            }
            var (unit, total) = ReturnPosting.Value(line, input.Quantity, remaining, remainingTotal);
            var returnLine = new MaterialDocumentLine { Document = d, ItemId = line.ItemId, Quantity = input.Quantity, UnitPrice = unit, Total = total };
            d.Lines.Add(returnLine);
            d.OutputKg += input.Quantity;
            d.Total += total;
            var cost = stock.Consume(batch, input.Quantity, d);
            var evidence = new DocumentReturnLine { DocumentLine = returnLine, OriginalLineId = line.Id, Condition = ReturnCondition.Good, Note = (input.Note ?? "").Trim(), Cost = cost };
            evidence.Allocations.Add(new ReturnAllocation { Batch = batch, Quantity = input.Quantity, Cost = cost });
            db.Add(evidence);
        }
        db.Add(new LedgerEntry { PartyId = original.PartyId!.Value, Document = d, Date = f.Date, Amount = -d.Total, Description = "مرتجع مشتريات " + d.Number + " عن " + original.Number });
        var refund = await ReturnPosting.Refund(db, treasury, f, d, customer: false);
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
        posting.Atomic(() => ReturnPosting.Cancel(db, stock, treasury, journal, periods, id, reason, version, DocumentKind.PurchaseReturn));
}
