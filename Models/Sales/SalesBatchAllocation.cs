namespace PlasticFactoryManagement.Models.Sales;
public class SalesBatchAllocation : AuditedEntity
{
    public int DocumentLineId { get; set; }
    public MaterialDocumentLine DocumentLine { get; set; } = null !;
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null !;
    public decimal Quantity { get; set; }
    public decimal Cost { get; set; }
    public decimal UnitCost { get; set; }
}
