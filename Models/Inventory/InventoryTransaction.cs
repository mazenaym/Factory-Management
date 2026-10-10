namespace PlasticFactoryManagement.Models.Inventory;
public class InventoryTransaction : AuditedEntity
{
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null !;
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null !;
    public decimal Quantity { get; set; }
    public decimal Cost { get; set; }
    public bool IsReversal { get; set; }
}
