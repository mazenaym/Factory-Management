using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class SalesService(ApplicationDbContext db, PostingService posting, InventoryService stock, LedgerService ledger, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateSaleViewModel f) => posting.Idempotent(f.RequestKey, "Sale", new
    { f.Date, f.CustomerId, f.Notes, f.Paid, f.PaymentMethod, f.Lines }, async () =>
    {
        await periods.Require(f.Date); // TASK-052
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == f.CustomerId && x.Kind == PartyKind.Customer && x.IsActive), "اختر عميلاً نشطاً");
        Rules.Require(f.Lines.Count > 0 && f.Lines.Count <= 100, "أدخل بنود الفاتورة");
        foreach (var line in f.Lines)
            await MaterialValidation.Line(db, line.ItemId, line.Quantity, line.UnitPrice);
        var d = new MaterialDocument
        {
            Kind = DocumentKind.Sale,
            Date = f.Date,
            PartyId = f.CustomerId,
            RequestKey = f.RequestKey,
            Number = await posting.Number("SAL", f.Date),
            Notes = f.Notes
        };
        db.Add(d);
        foreach (var l in f.Lines)
        {
            var line = new MaterialDocumentLine
            {
                Document = d,
                ItemId = l.ItemId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                Total = Rules.Money(l.Quantity * l.UnitPrice)
            };
            d.Lines.Add(line);
            d.Total += line.Total;
            d.OutputKg += l.Quantity;
            var allocations = l.Allocations.ToList();
            if (allocations.Count == 0)
            {
                foreach (var consumed in await stock.ConsumeItem(l.ItemId, l.Quantity, d))
                    line.Allocations.Add(new SalesBatchAllocation
                    {
                        Batch = consumed.Batch, Quantity = consumed.Quantity, Cost = consumed.Cost,
                        UnitCost = decimal.Round(consumed.Cost / consumed.Quantity, 6, MidpointRounding.ToZero)
                    });
                continue;
            }

            // Retained for internal legacy callers. Web allocations are never bound.

            Rules.Require(allocations.Sum(x => x.Quantity) == l.Quantity && allocations.Select(x => x.BatchId).Distinct().Count() == allocations.Count, "توزيع الدفعات يجب أن يساوي كمية البيع دون تكرار");
            foreach (var a in allocations)
            {
                var b = await db.Batches.SingleOrDefaultAsync(x => x.Id == a.BatchId && x.ItemId == l.ItemId);
                Rules.Require(b != null, "الدفعة لا تخص المادة المختارة");
                var cost = stock.Consume(b!, a.Quantity, d);
                line.Allocations.Add(new SalesBatchAllocation
                {
                    Batch = b!, Quantity = a.Quantity, Cost = cost,
                    UnitCost = decimal.Round(cost / a.Quantity, 6, MidpointRounding.ToZero)
                });
            }
        }

        db.Add(new LedgerEntry { PartyId = f.CustomerId!.Value, Document = d, Date = f.Date, Amount = d.Total, Description = d.Number });
        await db.SaveChangesAsync();
        await journal.PostDocument(d);
        Rules.Amount(f.Paid);
        Rules.Require(f.Paid <= d.Total, "التحصيل أكبر من قيمة الفاتورة");
        if (f.Paid > 0)
            await ledger.Record(new RecordPaymentViewModel { PartyId = f.CustomerId.Value, DocumentId = d.Id, Date = f.Date, Amount = f.Paid, Method = f.PaymentMethod });
        return d.Id;
    });
}
