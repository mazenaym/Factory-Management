using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Finance;
public class CreateChequeViewModel
{
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public int PartyId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; } = BusinessClock.Today;
    public string Reference { get; set; } = "";
    public string Bank { get; set; } = "";
}
