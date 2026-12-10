using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class SalesService(ApplicationDbContext db, PostingService posting, InventoryService stock, LedgerService ledger, JournalPostingService journal, PeriodGuard periods, CommercialService commercial, OrderService orders)
{
    // Sales without TASK-054 terms keep their original fingerprint (same JSON as before the new line fields existed).
    public Task<int> Create(CreateSaleViewModel f) => posting.Idempotent(f.RequestKey, "Sale", PaymentFingerprint.With(!f.HasCommercialTerms
        ? new { f.Date, f.CustomerId, f.Notes, f.Paid, f.PaymentMethod, Lines = f.Lines.Select(l => new { l.ItemId, l.Quantity, l.UnitPrice, l.Allocations }) }
        : (object)new { f.Date, f.CustomerId, f.Notes, f.Paid, f.PaymentMethod, f.Lines, f.PaymentTermId, f.DocumentDiscountAmount, f.CreditOverrideReason }, f.PaymentAccountId, f.PaymentApplyFee), async () =>
    {
        await periods.Require(f.Date); // TASK-052
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == f.CustomerId && x.Kind == PartyKind.Customer && x.IsActive), "اختر عميلاً نشطاً");
        Rules.Require(f.Lines.Count > 0 && f.Lines.Count <= 100, "أدخل بنود الفاتورة");
        foreach (var line in f.Lines)
            await MaterialValidation.Line(db, line.ItemId, line.Quantity, line.UnitPrice);
        // TASK-056: lines that fulfil a sales order are checked here, inside the serialized posting transaction, against everything already posted.
        var orderId = await orders.ValidateInvoice(OrderKind.SalesOrder, f.CustomerId!.Value, f.Lines.Select(l => new OrderService.InvoiceLine(l.SalesOrderLineId, l.ItemId, l.Quantity)).ToList());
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
        // TASK-054: discounts are calculated here only; line totals and the document total are NET.
        var commercialLines = f.Lines.Select(l => (new MaterialDocumentLine { Document = d, ItemId = l.ItemId, Quantity = l.Quantity, UnitPrice = l.UnitPrice }, l.DiscountPercent, l.DiscountAmount)).ToList();
        var priced = await commercial.Apply(d, PriceListKind.Sales, commercialLines, f.DocumentDiscountAmount, f.PaymentTermId);
        d.Total = priced.Net;
        Rules.Amount(f.Paid);
        Rules.Require(f.Paid <= d.Total, "التحصيل أكبر من قيمة الفاتورة");
        // Credit rule, inside the serialized posting transaction and before this sale's own ledger entry.
        var violation = await commercial.CreditViolation(f.CustomerId!.Value, d.Total - f.Paid, f.Date);
        if (violation != null)
        {
            Rules.Require(!string.IsNullOrWhiteSpace(f.CreditOverrideReason), "تجاوز شروط الائتمان: " + violation + ". للمتابعة يؤكد المدير/المالك بكتابة سبب التجاوز.");
            Rules.Require(commercial.CanOverride(), "تجاوز حد الائتمان يحتاج موافقة المدير أو المالك");
            var header = db.ChangeTracker.Entries<DocumentCommercialTerms>().Single(x => x.Entity.Document == d).Entity;
            header.CreditOverrideReason = f.CreditOverrideReason.Trim();
            header.CreditOverrideBy = commercial.CurrentUser() ?? "system";
        }
        for (var index = 0; index < f.Lines.Count; index++)
        {
            var l = f.Lines[index];
            var line = commercialLines[index].Item1;
            d.Lines.Add(line);
            d.OutputKg += l.Quantity;
            if (l.SalesOrderLineId is { } orderLineId) db.Add(new DocumentLineOrderLink { DocumentLine = line, SalesOrderLineId = orderLineId });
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
        if (orderId != null) await orders.Refresh(orderId.Value);
        await journal.PostDocument(d);
        if (f.Paid > 0)
            await ledger.Record(new RecordPaymentViewModel { PartyId = f.CustomerId.Value, DocumentId = d.Id, Date = f.Date, Amount = f.Paid, Method = f.PaymentMethod, CashAccountId = f.PaymentAccountId, ApplyFee = f.PaymentApplyFee });
        return d.Id;
    });
}
