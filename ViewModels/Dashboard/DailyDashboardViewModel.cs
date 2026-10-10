namespace PlasticFactoryManagement.ViewModels.Dashboard;

public class DailyDashboardViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public Dictionary<string, decimal> Metrics { get; set; } = [];
    public List<RecentActivityViewModel> Recent { get; set; } = [];
    public List<StockSummaryViewModel> Stock { get; set; } = [];
    public List<PartyBalanceViewModel> Debts { get; set; } = [];
    public List<Cheque> Cheques { get; set; } = [];
    public List<AssociationInstallment> Installments { get; set; } = [];
}
