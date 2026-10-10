namespace PlasticFactoryManagement.Models.Finance;
public class LedgerEntry : AuditedEntity
{
    public int PartyId { get; set; }
    public Party Party { get; set; } = null !;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public int? DocumentId { get; set; }
    public MaterialDocument? Document { get; set; }
    public int? PaymentId { get; set; }
    public PartyPayment? Payment { get; set; }
    public string Description { get; set; } = "";
}
