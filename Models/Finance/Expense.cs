namespace PlasticFactoryManagement.Models.Finance;
public class Expense : AuditedEntity
{
    public FinancialCorrection? Correction { get; set; }
    public DateOnly Date { get; set; }
    public int ExpenseCategoryId { get; set; }
    public ExpenseCategory ExpenseCategory { get; set; } = null !;
    public decimal Amount { get; set; }
    public string Notes { get; set; } = "";
    public string Description { get; set; } = "";
    public PaymentMethod Method { get; set; }
    public string Reference { get; set; } = "";
    // Account the expense was paid from at entry; null only for legacy rows that were reversed before treasury.
    public int? PaidFromAccountId { get; set; }
    public CashAccount? PaidFromAccount { get; set; }
    public int? DocumentId { get; set; }
    public MaterialDocument? Document { get; set; }
    // Receipt context only; this never capitalizes the expense into material cost.
    public int? PurchaseDocumentId { get; set; }
    public MaterialDocument? PurchaseDocument { get; set; }
    // Null is historical unknown treatment, never an inferred period expense.
    public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
    public ExpenseAllocationStatus? AllocationStatus { get; set; }
    public int? InventoryBatchId { get; set; }
    public InventoryBatch? InventoryBatch { get; set; }
    public ExpenseClassificationReview? ClassificationReview { get; set; }
    public ExpenseDirectCostLink? DirectCostLink { get; set; }
}
