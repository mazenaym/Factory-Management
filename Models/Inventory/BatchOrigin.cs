namespace PlasticFactoryManagement.Models.Inventory;
public class BatchOrigin : AuditedEntity
{
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null !;
    public int SourceBatchId { get; set; }
    public InventoryBatch SourceBatch { get; set; } = null !;
    public decimal Quantity { get; set; }
}
