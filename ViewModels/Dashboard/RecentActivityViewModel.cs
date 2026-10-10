namespace PlasticFactoryManagement.ViewModels.Dashboard;

public class RecentActivityViewModel
{
    public string Title { get; set; } = "";
    public string Detail { get; set; } = "";
    public string Url { get; set; } = "";
    public string Icon { get; set; } = "";
    public DateOnly Date { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }
}
