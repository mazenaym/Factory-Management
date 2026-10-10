using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Parties;

public class CreatePartyInlineViewModel
{
    [Required(ErrorMessage = "اكتب الاسم"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Name { get; set; } = "";
    [StringLength(50, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Phone { get; set; } = "";
}

