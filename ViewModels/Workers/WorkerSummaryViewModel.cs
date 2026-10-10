namespace PlasticFactoryManagement.ViewModels.Workers;

public class WorkerSummaryViewModel
{
    public Worker Worker { get; set; } = null!;
    public AttendanceStatus? TodayStatus { get; set; }
    public decimal AdvanceBalance { get; set; }
}
