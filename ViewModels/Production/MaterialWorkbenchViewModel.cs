using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.ViewModels.Production;

public class MaterialWorkbenchViewModel
{
    public List<MaterialStockViewModel> Materials { get; set; } = [];
    public MaterialStockViewModel? Selected { get; set; }
    public int? SuggestedStageId { get; set; }
    public string? Query { get; set; }
    public int Page { get; set; } = 1;
}
