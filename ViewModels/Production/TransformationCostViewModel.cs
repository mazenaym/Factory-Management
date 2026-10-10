namespace PlasticFactoryManagement.ViewModels.Production;

public class TransformationCostViewModel
{
    public MaterialDocument Document { get; init; } = null!;
    public List<InventoryBatch> Outputs { get; init; } = [];
    public decimal InputCost => Document.Inputs.Sum(x => x.Cost);
    public decimal NewlyAddedCost => Document.DirectCost;
    public decimal TotalCarriedCost => InputCost + NewlyAddedCost;
    public decimal AllocatedOutputCost => Outputs.Sum(x => x.OriginalCost);
    public decimal Difference => TotalCarriedCost - AllocatedOutputCost;
    public decimal DocumentRounding => Document.Total - TotalCarriedCost;
    public decimal DocumentLineDifference => Document.Total - Document.Lines.Sum(x => x.Total);
}
