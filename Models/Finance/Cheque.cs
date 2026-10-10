namespace PlasticFactoryManagement.Models.Finance;
public class Cheque : AuditedEntity
{
    public string Number { get; set; } = "";
    public string Bank { get; set; } = "";
    public int PartyId { get; set; }
    public Party Party { get; set; } = null !;
    public decimal Amount { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public ChequeStatus Status { get; set; }
    public int? PaymentId { get; set; }
    public PartyPayment? Payment { get; set; }
    public string Notes { get; set; } = "";
}
