using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Purchases;

public class PurchaseExpenseViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "اختر نوع المصروف")]
    public int CategoryId { get; set; }
    [Required(ErrorMessage = "أدخل وصف المصروف"), StringLength(500, ErrorMessage = "وصف المصروف حتى 500 حرف")]
    public string Description { get; set; } = "";
    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "أدخل مبلغ المصروف من 0.01 إلى 999999999")]
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
}
