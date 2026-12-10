namespace PlasticFactoryManagement.Models.Commercial;
// TASK-054: commercial terms of one party (customer or supplier), stored beside Party (one row per party).
// Kept out of the Party table so legacy-schema upgrade tests that insert parties through the current model keep working.
public class PartyCommercialTerms : AuditedEntity
{
    public int PartyId { get; set; }
    public Party Party { get; set; } = null!;
    public int? DefaultPaymentTermId { get; set; }
    public PaymentTerm? DefaultPaymentTerm { get; set; }
    public int? PriceListId { get; set; }
    public PriceList? PriceList { get; set; }
    // Customers only (service rule + check constraint by Kind is enforced in the service).
    public decimal? CreditLimit { get; set; }
    public int? MaxOverdueDays { get; set; }
}
