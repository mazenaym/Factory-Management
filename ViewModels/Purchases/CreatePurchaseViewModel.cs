using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Purchases;
public class CreatePurchaseViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public int? SupplierId { get; set; }

    [Range(0, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
    public decimal Paid { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public List<PurchaseLineViewModel> Lines { get; set; } = [new()];
    public List<PurchaseExpenseViewModel> Expenses { get; set; } = [];
}

