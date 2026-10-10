namespace PlasticFactoryManagement.ViewModels.Inventory;
public class BatchTraceabilityViewModel
{
    public required InventoryBatch Batch { get; init; }
    public List<BatchLineage> Parents { get; init; } = [];
    public List<BatchLineage> Children { get; init; } = [];
    public List<BatchOrigin> Origins { get; init; } = [];
    public List<BatchOrigin> Descendants { get; init; } = [];
    public List<SalesBatchAllocation> Sales { get; init; } = [];
    public List<InventoryTransaction> Movements { get; init; } = [];
}
