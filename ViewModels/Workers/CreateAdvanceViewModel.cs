using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Workers;
public class CreateAdvanceViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public int WorkerId { get; set; }
    public decimal Amount { get; set; }
    // Paying account; empty = default cash account.
    public int? PaidFromAccountId { get; set; }
    // TASK-059: charge the account's service fee as a separate movement.
    public bool ApplyFee { get; set; }
}

