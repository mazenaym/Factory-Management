namespace PlasticFactoryManagement.ViewModels.Reports;
public class ReportPageViewModel
{
    public string Title { get; set; } = "";
    public string[] Columns { get; set; } = [];
    public List<string[]> Rows { get; set; } = [];
    public Dictionary<int, string> ActionLinks { get; set; } = [];
    public string ActionLabel { get; set; } = "عرض / عكس";
    public int Page { get; set; } = 1;
    public string Type { get; set; } = "";
    public SaleCostSummaryViewModel? SalesSummary { get; set; }
    public List<string> Notices { get; set; } = [];
    public List<ExpenseCategoryTotalViewModel> ExpenseCategories { get; set; } = [];
}
