using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Parties;
public class EditSupplierViewModel
{
    public int Id { get; set; }
    [StringLength(24, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string OriginalRowVersion { get; set; } = "";

    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public decimal OpeningBalance { get; set; }
    public DateOnly StartDate { get; set; } = BusinessClock.Today;
}

