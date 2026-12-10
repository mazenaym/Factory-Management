using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ExpenseService(ApplicationDbContext db, PostingService posting, ExpenseClassificationService classification, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateExpenseViewModel f)
    {
        // Preserve exact replay of pre-classification requests, without allowing new unknown postings.
        object payload = f.AccountingTreatment == null && f.InventoryBatchId == null && !f.ConfirmIncludedInOperationCost
            ? (object)new { f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.CategoryId, f.DocumentId, f.Name, f.Notes, f.Method, f.Reference }
            : new { f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.CategoryId, f.DocumentId, f.Name, f.Notes, f.Method, f.Reference,
                f.AccountingTreatment, f.InventoryBatchId, f.ConfirmIncludedInOperationCost };
        if (f.PurchaseDocumentId.HasValue) payload = new { Expense = payload, f.PurchaseDocumentId };
        if (f.PaidFromAccountId.HasValue) payload = new { Expense = payload, f.PaidFromAccountId };
        if (f.ApplyFee) payload = new { Expense = payload, f.ApplyFee }; // TASK-059
        return posting.Idempotent(f.RequestKey, "Expense", payload, async () =>
        {
            Rules.Require(f.Amount > 0 && !string.IsNullOrWhiteSpace(f.Name) && f.Name.Length <= 500, "المبلغ والوصف مطلوبان؛ الوصف حتى 500 حرف");
            Rules.Amount(f.Amount);
            Rules.Require(f.Date != default && f.Notes.Length <= 2000 && f.Reference.Length <= 2000, "التاريخ مطلوب؛ المرجع والملاحظات حتى 2000 حرف");
            await periods.Require(f.Date); // TASK-052
            Rules.Require(Enum.IsDefined(f.Method) && f.Method != PaymentMethod.Cheque, "سجل المصروف بعد الدفع النقدي أو البنكي");
            Rules.Require(await db.Set<ExpenseCategory>().AnyAsync(x => x.Id == f.CategoryId), "اختر فئة المصروف");
            if (f.PurchaseDocumentId.HasValue)
            {
                Rules.Require(f.AccountingTreatment == ExpenseAccountingTreatment.PeriodOperating, "مصاريف الوارد الإضافية مستقلة عن تكلفة المخزون");
                Rules.Require(await db.Documents.AnyAsync(x => x.Id == f.PurchaseDocumentId && x.Kind == DocumentKind.Purchase && x.Status == DocumentStatus.Finalized), "اختر مستند وارد معتمداً لربط المصروف");
            }
            var account = await treasury.Resolve(f.PaidFromAccountId, f.Method);
            var status = await classification.Validate(f.AccountingTreatment, f.DocumentId, f.InventoryBatchId, f.Amount, f.Reference, f.ConfirmIncludedInOperationCost);
            var expense = new Expense { Date = f.Date, Amount = f.Amount, ExpenseCategoryId = f.CategoryId, Description = f.Name.Trim(), Notes = f.Notes, Method = f.Method, Reference = f.Reference,
                DocumentId = f.DocumentId, PurchaseDocumentId = f.PurchaseDocumentId, InventoryBatchId = f.InventoryBatchId, AccountingTreatment = f.AccountingTreatment, AllocationStatus = status, PaidFromAccountId = account.Id };
            db.Add(expense);
            var movement = treasury.Post(account, new CashTransaction { Date = f.Date, Amount = -f.Amount, Kind = CashTransactionKind.ExpensePayment, Expense = expense, Description = "مصروف: " + expense.Description });
            if (f.AccountingTreatment == ExpenseAccountingTreatment.DirectProduction) classification.Link(expense, f.DocumentId!.Value, f.Reference);
            await journal.PostExpense(expense);
            await treasury.ApplyFee(account, movement, f.ApplyFee); // TASK-059
            await db.SaveChangesAsync();
            return expense.Id;
        });
    }
}
