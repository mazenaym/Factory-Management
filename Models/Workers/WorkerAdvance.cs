namespace PlasticFactoryManagement.Models.Workers;
public class WorkerAdvance : AuditedEntity
{
    public FinancialCorrection? Correction { get; set; }
    public int WorkerId { get; set; }
    public Worker Worker { get; set; } = null !;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public decimal DeductedAmount { get; set; }
    public string Notes { get; set; } = "";
    public int? PaidFromAccountId { get; set; }
    public CashAccount? PaidFromAccount { get; set; }
}
