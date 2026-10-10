using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Workers;

public class EditAttendanceViewModel
{
    public int Id { get; set; }
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string OriginalRowVersion { get; set; } = "";
    public AttendanceStatus Status { get; set; }
    public decimal DayFraction { get; set; }
    public decimal OvertimeHours { get; set; }
    public string Notes { get; set; } = "";
    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Reason { get; set; } = "";
}

