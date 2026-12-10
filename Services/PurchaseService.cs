using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class PurchaseService(ApplicationDbContext db, PostingService posting, InventoryService stock, LedgerService ledger, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods, CommercialService commercial, OrderService orders)
{
    public Task<int> Create(CreatePurchaseViewModel f) => posting.Idempotent(f.RequestKey, "Purchase", PaymentFingerprint.With(
    // Keep fingerprints of existing purchases without expenses / TASK-054 terms replayable.
    f.HasCommercialTerms ? new { f.Date, f.SupplierId, f.Notes, f.Paid, f.PaymentMethod, f.Lines, f.Expenses, f.PaymentTermId, f.DocumentDiscountAmount }
        : f.Expenses.Count == 0 ? (object)new { f.Date, f.SupplierId, f.Notes, f.Paid, f.PaymentMethod, Lines = f.Lines.Select(l => new { l.ItemId, l.Quantity, l.UnitPrice }) }
        : new { f.Date, f.SupplierId, f.Notes, f.Paid, f.PaymentMethod, Lines = f.Lines.Select(l => new { l.ItemId, l.Quantity, l.UnitPrice }), f.Expenses }, f.PaymentAccountId, f.PaymentApplyFee), async () =>
    {
        await periods.Require(f.Date); // TASK-052
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == f.SupplierId && x.Kind == PartyKind.Supplier && x.IsActive), "اختر مورداً نشطاً");
        Rules.Require(f.Expenses.Count <= 100, "الحد الأقصى 100 بند للمصاريف الإضافية");
        foreach (var expense in f.Expenses)
        {
            Rules.Amount(expense.Amount);
            Rules.Require(expense.Amount > 0 && !string.IsNullOrWhiteSpace(expense.Description) && expense.Description.Length <= 500, "أدخل قيمة ووصف المصروف (حتى 500 حرف)");
            Rules.Require(Enum.IsDefined(expense.Method) && expense.Method != PaymentMethod.Cheque, "اختر طريقة دفع المصروف النقدية أو البنكية");
            Rules.Require(await db.Set<ExpenseCategory>().AnyAsync(x => x.Id == expense.CategoryId), "اختر فئة المصروف");
        }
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
        // TASK-056: lines that fulfil a purchase order are checked inside the serialized posting transaction.
        var orderId = await orders.ValidateInvoice(OrderKind.PurchaseOrder, f.SupplierId!.Value, f.Lines.Select(l => new OrderService.InvoiceLine(l.PurchaseOrderLineId, l.ItemId, l.Quantity)).ToList());
        // TASK-054: purchase discounts reduce the batch cost (the batch is received at the NET line value).
        var commercialLines = f.Lines.Select(l => (new MaterialDocumentLine { Document = d, ItemId = l.ItemId, Quantity = l.Quantity, UnitPrice = l.UnitPrice }, l.DiscountPercent, l.DiscountAmount)).ToList();
        d.Total = (await commercial.Apply(d, PriceListKind.Purchase, commercialLines, f.DocumentDiscountAmount, f.PaymentTermId)).Net;
        for (var index = 0; index < f.Lines.Count; index++)
        {
            var l = f.Lines[index];
            var line = commercialLines[index].Item1;
            d.Lines.Add(line);
            d.InputKg += l.Quantity;
            if (l.PurchaseOrderLineId is { } orderLineId) db.Add(new DocumentLineOrderLink { DocumentLine = line, PurchaseOrderLineId = orderLineId });
            var batch = await stock.Receive(d, line, line.Total);
            db.Add(new BatchOrigin { Batch = batch, SourceBatch = batch, Quantity = batch.OriginalKg });
        }

        db.Add(new LedgerEntry { PartyId = f.SupplierId!.Value, Document = d, Date = f.Date, Amount = d.Total, Description = d.Number });
        await journal.PostDocument(d);
        Rules.Amount(f.Paid);
        Rules.Require(f.Paid <= d.Total, "السداد أكبر من قيمة الفاتورة");
        if (f.Paid > 0)
            await ledger.Record(new RecordPaymentViewModel { PartyId = f.SupplierId.Value, DocumentId = d.Id, Date = f.Date, Amount = f.Paid, Method = f.PaymentMethod, CashAccountId = f.PaymentAccountId, ApplyFee = f.PaymentApplyFee });
        foreach (var expense in f.Expenses)
        {
            // Paid at entry from the default account of its method.
            var account = await treasury.Resolve(null, expense.Method);
            var saved = new Expense
            {
                PurchaseDocument = d, Date = f.Date, ExpenseCategoryId = expense.CategoryId,
                Description = expense.Description.Trim(), Amount = expense.Amount, Method = expense.Method,
                AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating,
                AllocationStatus = ExpenseAllocationStatus.NotApplicable, PaidFromAccount = account
            };
            db.Add(saved);
            treasury.Post(account, new CashTransaction { Date = f.Date, Amount = -expense.Amount, Kind = CashTransactionKind.ExpensePayment, Expense = saved, Description = "مصروف وارد " + d.Number + ": " + saved.Description });
            await journal.PostExpense(saved);
        }
        await db.SaveChangesAsync();
        if (orderId != null) await orders.Refresh(orderId.Value);
        return d.Id;
    });
}
