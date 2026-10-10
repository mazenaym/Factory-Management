using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class SalesService(ApplicationDbContext db, PostingService posting, InventoryService stock, LedgerService ledger)
{
    public Task<int> Create(CreateSaleViewModel f) => posting.Idempotent(f.RequestKey, "Sale", new
    { f.Date, f.CustomerId, f.Notes, f.Paid, f.PaymentMethod, f.Lines }, async () =>
    {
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
                var candidates = await db.Batches.Where(x => x.ItemId == l.ItemId && x.AvailableKg > 0 && x.Date <= f.Date).OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
                var remaining = l.Quantity;
                foreach (var b in candidates)
                {
                    var q = Math.Min(remaining, b.AvailableKg);
                    if (q <= 0)
                        continue;
                    allocations.Add(new BatchAllocationViewModel { BatchId = b.Id, Quantity = q });
                    remaining -= q;
                    if (remaining == 0)
                        break;
                }

                if (remaining > 0)
                {
                    var itemName = await db.Items.Where(x => x.Id == l.ItemId).Select(x => x.Name).SingleAsync();
                    throw new BusinessException($"المخزون غير كافٍ للصنف «{itemName}»: المطلوب {l.Quantity:0.###} كجم، والمتاح حتى تاريخ الفاتورة {l.Quantity - remaining:0.###} كجم. قلل كمية البيع أو سجل الوارد أولاً.");
                }
            }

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
        Rules.Amount(f.Paid);
        Rules.Require(f.Paid <= d.Total, "التحصيل أكبر من قيمة الفاتورة");
        if (f.Paid > 0)
            await ledger.Record(new RecordPaymentViewModel { PartyId = f.CustomerId.Value, DocumentId = d.Id, Date = f.Date, Amount = f.Paid, Method = f.PaymentMethod });
        return d.Id;
    });
}
