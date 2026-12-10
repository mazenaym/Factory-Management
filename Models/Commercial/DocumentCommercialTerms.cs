using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Commercial;
// TASK-054: commercial header of a posted sale or purchase (one row per document). Documents posted before TASK-054
// have no row and are read as: no discount, Gross = Total, cash term, DueDate = document date.
// MaterialDocument.Total stays the NET payable amount (ledger, payments and journal use it).
public class DocumentCommercialTerms : AuditedEntity
{
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null!;
    public int? PaymentTermId { get; set; }
    public PaymentTerm? PaymentTerm { get; set; }
    public int DaysNet { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal GrossTotal { get; set; }
    public decimal LineDiscountTotal { get; set; }
    public decimal DocumentDiscountAmount { get; set; }
    public decimal DiscountTotal { get; set; }
    [MaxLength(500)]
    public string CreditOverrideReason { get; set; } = "";
    [MaxLength(256)]
    public string CreditOverrideBy { get; set; } = "";
}
