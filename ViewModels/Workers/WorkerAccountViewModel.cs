namespace PlasticFactoryManagement.ViewModels.Workers;

public class WorkerAccountViewModel
{
    public Worker Worker { get; set; } = null!;
    public decimal AdvanceBalance { get; set; }
    public List<Attendance> Attendance { get; set; } = [];
    public List<WorkerAdvance> Advances { get; set; } = [];
    public List<PayrollLine> Payroll { get; set; } = [];
}
