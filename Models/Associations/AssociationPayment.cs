namespace PlasticFactoryManagement.Models.Associations;
public class AssociationPayment : AuditedEntity
{
    public FinancialCorrection? Correction { get; set; }
    public int AssociationInstallmentId { get; set; }
    public AssociationInstallment AssociationInstallment { get; set; } = null !;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
}
