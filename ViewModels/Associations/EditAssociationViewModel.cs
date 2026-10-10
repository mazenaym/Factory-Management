using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Associations;

public class EditAssociationViewModel
{
    public int Id { get; set; }
    public string Version { get; set; } = "";
    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(160, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Name { get; set; } = "";
    public decimal MonthlyAmount { get; set; }
    public DateOnly Start { get; set; }
    public int Months { get; set; }
    public int PayoutTurn { get; set; }
    public int PaymentDay { get; set; }
    public bool ApplyToUnpaid { get; set; }
}

