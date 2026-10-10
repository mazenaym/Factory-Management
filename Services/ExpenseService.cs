using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ExpenseService(ApplicationDbContext db, PostingService posting, ExpenseClassificationService classification)
{
    public Task<int> Create(CreateExpenseViewModel f)
    {
        // Preserve exact replay of pre-classification requests, without allowing new unknown postings.
        object payload = f.AccountingTreatment == null && f.InventoryBatchId == null && !f.ConfirmIncludedInOperationCost
            ? (object)new { f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.CategoryId, f.DocumentId, f.Name, f.Notes, f.Method, f.Reference }
            : new { f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.CategoryId, f.DocumentId, f.Name, f.Notes, f.Method, f.Reference,
                f.AccountingTreatment, f.InventoryBatchId, f.ConfirmIncludedInOperationCost };
        return posting.Idempotent(f.RequestKey, "Expense", payload, async () =>
        {
            Rules.Require(f.Amount > 0 && !string.IsNullOrWhiteSpace(f.Name) && f.Name.Length <= 500, "المبلغ والوصف مطلوبان؛ الوصف حتى 500 حرف");
            Rules.Amount(f.Amount);
            Rules.Require(f.Date != default && f.Notes.Length <= 2000 && f.Reference.Length <= 2000, "التاريخ مطلوب؛ المرجع والملاحظات حتى 2000 حرف");
            Rules.Require(Enum.IsDefined(f.Method) && f.Method != PaymentMethod.Cheque, "سجل المصروف بعد الدفع النقدي أو البنكي");
            Rules.Require(await db.Set<ExpenseCategory>().AnyAsync(x => x.Id == f.CategoryId), "اختر فئة المصروف");
            var status = await classification.Validate(f.AccountingTreatment, f.DocumentId, f.InventoryBatchId, f.Amount, f.Reference, f.ConfirmIncludedInOperationCost);
            var expense = new Expense { Date = f.Date, Amount = f.Amount, ExpenseCategoryId = f.CategoryId, Description = f.Name.Trim(), Notes = f.Notes, Method = f.Method, Reference = f.Reference,
                DocumentId = f.DocumentId, InventoryBatchId = f.InventoryBatchId, AccountingTreatment = f.AccountingTreatment, AllocationStatus = status };
            db.Add(expense);
            if (f.AccountingTreatment == ExpenseAccountingTreatment.DirectProduction) classification.Link(expense, f.DocumentId!.Value, f.Reference);
            await db.SaveChangesAsync();
            return expense.Id;
        });
    }
}
