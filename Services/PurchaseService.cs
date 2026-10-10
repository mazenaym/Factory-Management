using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class PurchaseService(ApplicationDbContext db, PostingService posting, InventoryService stock, LedgerService ledger)
{
    public Task<int> Create(CreatePurchaseViewModel f) => posting.Idempotent(f.RequestKey, "Purchase", new
    { f.Date, f.SupplierId, f.Notes, f.Paid, f.PaymentMethod, f.Lines }, async () =>
    {
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == f.SupplierId && x.Kind == PartyKind.Supplier && x.IsActive), "اختر مورداً نشطاً");
        var d = new MaterialDocument
        {
            Kind = DocumentKind.Purchase,
            Date = f.Date,
            PartyId = f.SupplierId,
            RequestKey = f.RequestKey,
            Number = await posting.Number("PUR", f.Date),
            Notes = f.Notes
        };
        db.Add(d);
        Rules.Require(f.Lines.Count > 0 && f.Lines.Count <= 100, "أدخل بنود الفاتورة");
        foreach (var line in f.Lines)
            await MaterialValidation.Line(db, line.ItemId, line.Quantity, line.UnitPrice);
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
            d.InputKg += l.Quantity;
            var batch = await stock.Receive(d, line, line.Total);
            db.Add(new BatchOrigin { Batch = batch, SourceBatch = batch, Quantity = batch.OriginalKg });
        }

        db.Add(new LedgerEntry { PartyId = f.SupplierId!.Value, Document = d, Date = f.Date, Amount = d.Total, Description = d.Number });
        Rules.Amount(f.Paid);
        Rules.Require(f.Paid <= d.Total, "السداد أكبر من قيمة الفاتورة");
        if (f.Paid > 0)
            await ledger.Record(new RecordPaymentViewModel { PartyId = f.SupplierId.Value, DocumentId = d.Id, Date = f.Date, Amount = f.Paid, Method = f.PaymentMethod });
        await db.SaveChangesAsync();
        return d.Id;
    });
}
