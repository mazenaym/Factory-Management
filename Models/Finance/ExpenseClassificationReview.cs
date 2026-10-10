using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Finance;

/// <summary>Explicit, append-only classification of an originally unknown expense.</summary>
public class ExpenseClassificationReview : AuditedEntity
{
    public int ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;
    public ExpenseAccountingTreatment AccountingTreatment { get; set; }
    public ExpenseAllocationStatus AllocationStatus { get; set; }
    public int? DocumentId { get; set; }
    public MaterialDocument? Document { get; set; }
    public int? InventoryBatchId { get; set; }
    public InventoryBatch? InventoryBatch { get; set; }
    [MaxLength(1000)] public string Reason { get; set; } = "";
}
