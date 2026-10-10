using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Finance;

public class ReverseFinancialViewModel
{
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public FinancialCorrectionKind Kind { get; set; }
    public int Id { get; set; }
    [Required(ErrorMessage = "هذا الحقل مطلوب")]
    public string Version { get; set; } = "";
    public DateOnly Date { get; set; } = BusinessClock.Today;
    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Reason { get; set; } = "";
    [BindNever]
    public string Description { get; set; } = "";
    [BindNever]
    public decimal Amount { get; set; }
    [BindNever]
    public DateOnly OriginalDate { get; set; }
    [BindNever]
    public FinancialCorrection? Correction { get; set; }
    [BindNever]
    public string? BlockReason { get; set; }
}

