namespace PlasticFactoryManagement.Models.Production;
public class TransformationInput : AuditedEntity
{
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null !;
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null !;
    public decimal Quantity { get; set; }
    public decimal Cost { get; set; }
}
