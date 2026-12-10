namespace PlasticFactoryManagement.Models.Commercial;
// TASK-054 AppSettings: single row (Id 1, seeded by migration).
public class CommercialSettings : AuditedEntity
{
    public decimal MaxLineDiscountPercent { get; set; } = 100;
    public decimal MaxDocumentDiscountPercent { get; set; } = 100;
}
