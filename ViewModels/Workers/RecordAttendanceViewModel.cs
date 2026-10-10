using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Workers;
public class RecordAttendanceViewModel
{
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public int WorkerId { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; }
    public decimal DayFraction { get; set; } = 1;
    public decimal OvertimeHours { get; set; }
}
