namespace PlasticFactoryManagement.ViewModels.Workers;

public class DailyAttendanceViewModel
{
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public List<DailyAttendanceRowViewModel> Rows { get; set; } = [];
}
