using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Documents;
// TASK-058: company profile form (Admin/Owner). The logo is uploaded separately and validated by CompanySettingsService.
public class CompanySettingsViewModel
{
    [Required(ErrorMessage = "اسم الشركة مطلوب"), StringLength(200, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Name { get; set; } = "";
    [StringLength(200, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Activity { get; set; } = "";
    [StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Address { get; set; } = "";
    [StringLength(200, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Phones { get; set; } = "";
    [StringLength(60, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string CommercialRegister { get; set; } = "";
    [StringLength(60, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string TaxNumber { get; set; } = "";
    [StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string FooterText { get; set; } = "";
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string InvoiceTerms { get; set; } = "";
    public bool ThermalReceiptEnabled { get; set; }
    public bool RemoveLogo { get; set; }
    public bool HasLogo { get; set; }
}
