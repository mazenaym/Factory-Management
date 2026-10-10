using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Associations;
public class AssociationInstallment : AuditedEntity
{
    public bool IsDeleted { get; set; }
    public int SavingAssociationId { get; set; }
    public SavingAssociation SavingAssociation { get; set; } = null !;
    public int Period { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public List<AssociationPayment> Payments { get; set; } = [];
}
