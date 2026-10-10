using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Workers;

public class DailyAttendanceRowViewModel
{
    public int WorkerId { get; set; }
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "حدد حالة كل عامل قبل الحفظ")]
    public AttendanceStatus? Status { get; set; }
    public decimal OvertimeHours { get; set; }
    public decimal DayFraction { get; set; } = .5m;
    public string Notes { get; set; } = "";
}
