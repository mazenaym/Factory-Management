using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Finance;
public class CreateExpenseViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Notes { get; set; } = "";
    public int CategoryId { get; set; }
    public int? DocumentId { get; set; }
    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Reference { get; set; } = "";
    [Required(ErrorMessage = "هذا الحقل مطلوب")] public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
    public int? InventoryBatchId { get; set; }
    public bool ConfirmIncludedInOperationCost { get; set; }
}


