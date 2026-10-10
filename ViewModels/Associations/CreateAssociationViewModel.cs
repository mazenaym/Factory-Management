using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Associations;
public class CreateAssociationViewModel
{
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public int Months { get; set; } = 12;
    public int PayoutTurn { get; set; } = 1;
    public int PaymentDay { get; set; } = 10;
}
