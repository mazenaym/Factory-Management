namespace PlasticFactoryManagement.Models.Inventory;
public class BatchLineage : AuditedEntity
{
    public int ParentBatchId { get; set; }
    public InventoryBatch ParentBatch { get; set; } = null !;
    public int ChildBatchId { get; set; }
    public InventoryBatch ChildBatch { get; set; } = null !;
    public decimal OutputKgAttributed { get; set; }
    public string Method { get; set; } = "Proportional";
}
