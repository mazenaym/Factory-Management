using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Finance;
public class EditExpenseCategoryViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
}

