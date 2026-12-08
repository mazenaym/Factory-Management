namespace PlasticFactoryManagement.Models.Finance;
public class BankReconciliation : AuditedEntity
{
    public int CashAccountId { get; set; }
    public CashAccount CashAccount { get; set; } = null!;
    public DateOnly StatementDate { get; set; }
    public decimal StatementEndingBalance { get; set; }
    public ReconciliationStatus Status { get; set; } = ReconciliationStatus.Draft;
    public string Notes { get; set; } = "";
    // Required when finalized with a non-zero difference.
    public string DifferenceReason { get; set; } = "";
    public decimal FinalDifference { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public string? FinalizedBy { get; set; }
}
