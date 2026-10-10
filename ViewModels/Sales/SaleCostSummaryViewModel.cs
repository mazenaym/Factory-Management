namespace PlasticFactoryManagement.ViewModels.Sales;

public class SaleCostSummaryViewModel
{
    public decimal Revenue { get; init; }
    public decimal CostOfGoodsSold { get; init; }
    public decimal GrossProfit => Revenue - CostOfGoodsSold;
    public decimal? GrossMarginPercentage => Revenue == 0 ? null : GrossProfit / Revenue * 100;
}
