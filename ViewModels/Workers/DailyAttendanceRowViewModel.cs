using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Workers;

public class DailyAttendanceRowViewModel
{
    public int WorkerId { get; set; }
    public string Name { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public string WorkerShift { get; set; } = "";
    public string Code => "EMP-" + WorkerId.ToString("D5");
    public AttendanceStatus? Status { get; set; }
    public decimal? OvertimeHours { get; set; }
    public decimal DayFraction { get; set; } = .5m;
    [Range(0, 24, ErrorMessage = "ساعات التأخير من 0 إلى 24")]
    public int? LateHours { get; set; }
    [Range(0, 59, ErrorMessage = "دقائق التأخير من 0 إلى 59")]
    public int? LateMinutes { get; set; }
    public int LateTotalMinutes => (LateHours ?? 0) * 60 + (LateMinutes ?? 0);
    [Range(0, 1000000000, ErrorMessage = "الخصم لا يمكن أن يكون سالباً")]
    public decimal? Deduction { get; set; }
    public string? Shift { get; set; } = "";
    public string? Notes { get; set; } = "";
}
