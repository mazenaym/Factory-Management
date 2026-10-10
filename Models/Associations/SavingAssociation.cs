using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Associations;
public class SavingAssociation : AuditedEntity
{
    public bool IsDeleted { get; set; }
    public string Name { get; set; } = "";
    public decimal MonthlyAmount { get; set; }
    public DateOnly Start { get; set; }
    public int Months { get; set; }
    public int PayoutTurn { get; set; }
    public int PaymentDay { get; set; }
    public List<AssociationInstallment> Installments { get; set; } = [];
}
