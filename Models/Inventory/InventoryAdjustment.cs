using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Inventory;
// TASK-053: manual adjustment of one batch (positive = found, negative = loss). Posted through a MaterialDocument
// (Kind InventoryAdjustment, same ADJ number) so the movement ledger, journal and cancellation rules stay uniform.
public class InventoryAdjustment : AuditedEntity
{
    [MaxLength(50)]
    public string Number { get; set; } = "";
    public Guid RequestKey { get; set; }
    public DateOnly Date { get; set; }
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null!;
    public decimal Kg { get; set; }
    public decimal Cost { get; set; }
    public AdjustmentReason Reason { get; set; }
    [MaxLength(1000)]
    public string ReasonText { get; set; } = "";
    public DocumentStatus Status { get; set; } = DocumentStatus.Finalized;
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null!;
    [MaxLength(1000)]
    public string CancellationReason { get; set; } = "";
}
