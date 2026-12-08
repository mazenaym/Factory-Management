using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Finance;

public class ReviewExpenseViewModel
{
    [BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
    public int Id { get; set; }
    [Required(ErrorMessage = "هذا الحقل مطلوب")] public string Version { get; set; } = "";
    [Required(ErrorMessage = "هذا الحقل مطلوب")] public ExpenseAccountingTreatment? AccountingTreatment { get; set; }
    public int? DocumentId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public int? InventoryBatchId { get; set; }
    public string Reference { get; set; } = "";
    public bool ConfirmIncludedInOperationCost { get; set; }
    [Required(ErrorMessage = "هذا الحقل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Reason { get; set; } = "";
    [BindNever] public Expense? Expense { get; set; }
}

