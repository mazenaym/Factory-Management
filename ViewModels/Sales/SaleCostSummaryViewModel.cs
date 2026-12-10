namespace PlasticFactoryManagement.ViewModels.Sales;

public class SaleCostSummaryViewModel
{
    public decimal Revenue { get; init; }
    public decimal CostOfGoodsSold { get; init; }
    public decimal GrossProfit => Revenue - CostOfGoodsSold;
    public decimal? GrossMarginPercentage => Revenue == 0 ? null : GrossProfit / Revenue * 100;
    // TASK-055: finalized returns (credited NET value and the saved cost that left COGS, good and damaged).
    public decimal ReturnedRevenue { get; init; }
    public decimal ReturnedCost { get; init; }
    public bool HasReturns => ReturnedRevenue != 0 || ReturnedCost != 0;
    public decimal NetRevenue => Revenue - ReturnedRevenue;
    public decimal NetCost => CostOfGoodsSold - ReturnedCost;
    public decimal NetGrossProfit => NetRevenue - NetCost;
    public decimal? NetMarginPercentage => NetRevenue == 0 ? null : NetGrossProfit / NetRevenue * 100;
}
