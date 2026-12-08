namespace PlasticFactoryManagement.Models.Finance;
public class CashTransfer : AuditedEntity
{
    public Guid RequestKey { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public int FromAccountId { get; set; }
    public CashAccount FromAccount { get; set; } = null!;
    public int ToAccountId { get; set; }
    public CashAccount ToAccount { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Reference { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool Cancelled { get; set; }
    public string CancellationReason { get; set; } = "";
}
