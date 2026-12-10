using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Workers;
public class EditWorkerViewModel
{
    public int Id { get; set; }
    [StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string OriginalRowVersion { get; set; } = "";

    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
    public string Phone { get; set; } = "";
    [StringLength(100, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string? JobTitle { get; set; } = "";
    [StringLength(100, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string? Shift { get; set; } = "";
    public decimal WeeklyWage { get; set; }
    public decimal OvertimeRate { get; set; }
    public DateOnly StartDate { get; set; } = BusinessClock.Today;
}

