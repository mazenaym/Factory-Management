using System.ComponentModel.DataAnnotations;
using PlasticFactoryManagement.Models;

namespace PlasticFactoryManagement.ViewModels.Finance;
public class RecordPaymentViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public int PartyId { get; set; }
    public int? DocumentId { get; set; }
    public DateOnly Date { get; set; } = BusinessClock.Today;

    [Range(0.01, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    // Treasury account; empty = default account of the method type.
    public int? CashAccountId { get; set; }
    // TASK-059: charge the account's service fee as its own movement ("تطبيق رسوم الخدمة").
    public bool ApplyFee { get; set; }
    public string Reference { get; set; } = "";
    public string Notes { get; set; } = "";
}

