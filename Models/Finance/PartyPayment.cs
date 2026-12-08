namespace PlasticFactoryManagement.Models.Finance;
public class PartyPayment : AuditedEntity
{
    public Guid RequestKey { get; set; }
    public int PartyId { get; set; }
    public Party Party { get; set; } = null !;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public int? DocumentId { get; set; }
    public MaterialDocument? Document { get; set; }
    public string Reference { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool Cancelled { get; set; }
    // Treasury account that received / paid the money (null only for cancelled legacy rows).
    public int? CashAccountId { get; set; }
    public CashAccount? CashAccount { get; set; }
}
