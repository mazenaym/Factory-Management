using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Returns;
// TASK-055: return header of a sales return (SRT) or purchase return (PRT). The return itself is a MaterialDocument
// (Kind SaleReturn / PurchaseReturn, same number) so stock movements, party ledger, journal and cancellation stay uniform.
// Kept in a 1:1 side table: older schemas used by upgrade tests never see new MaterialDocument columns.
public class DocumentReturn : AuditedEntity
{
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null!;
    public int OriginalDocumentId { get; set; }
    public MaterialDocument OriginalDocument { get; set; } = null!;
    public ReturnReason Reason { get; set; }
    [MaxLength(1000)]
    public string ReasonText { get; set; } = "";
    // Optional cash refund posted with the return (0 = the credit stays on the party account).
    public decimal RefundAmount { get; set; }
    public int? RefundCashAccountId { get; set; }
    public CashAccount? RefundCashAccount { get; set; }
    public int? RefundTransactionId { get; set; }
    public CashTransaction? RefundTransaction { get; set; }
}

// One per return line (1:1 with the return's MaterialDocumentLine). Line Total is the credit value at the original net price.
public class DocumentReturnLine : AuditedEntity
{
    public int DocumentLineId { get; set; }
    public MaterialDocumentLine DocumentLine { get; set; } = null!;
    public int OriginalLineId { get; set; }
    public MaterialDocumentLine OriginalLine { get; set; } = null!;
    public ReturnCondition Condition { get; set; } = ReturnCondition.Good;
    // Sales: saved allocation cost returned (to stock when Good, to loss when Damaged). Purchases: batch cost removed.
    public decimal Cost { get; set; }
    [MaxLength(500)]
    public string Note { get; set; } = "";
    public List<ReturnAllocation> Allocations { get; set; } = [];
}

// Which batch (and, for sales, which saved sale allocation) a return line used, with its quantity and cost.
public class ReturnAllocation : AuditedEntity
{
    public int ReturnLineId { get; set; }
    public DocumentReturnLine ReturnLine { get; set; } = null!;
    public int? SalesAllocationId { get; set; }
    public SalesBatchAllocation? SalesAllocation { get; set; }
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal Cost { get; set; }
}
