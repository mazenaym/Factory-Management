namespace PlasticFactoryManagement.ViewModels.Production;

public class BatchWorkbenchViewModel
{
    public List<InventoryBatch> Batches { get; set; } = [];
    public InventoryBatch? Selected { get; set; }
    public List<BatchOrigin> Origins { get; set; } = [];
    public List<BatchLineage> Children { get; set; } = [];
    public int? SuggestedStageId { get; set; }
    public string? Query { get; set; }
    public int Page { get; set; } = 1;
}
