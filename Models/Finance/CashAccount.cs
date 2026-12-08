namespace PlasticFactoryManagement.Models.Finance;
public class CashAccount : AuditedEntity
{
    public string Name { get; set; } = "";
    public CashAccountType Type { get; set; }
    public string BankName { get; set; } = "";
    // Free text label only (e.g. last 4 digits); never a full account or card number.
    public string AccountReference { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool AllowNegative { get; set; }
    public bool IsDefaultForCash { get; set; }
    public bool IsDefaultForBank { get; set; }
    // Cached SUM(CashTransaction.Amount); changed only inside posting transactions.
    public decimal CurrentBalance { get; set; }
    // General-ledger account created automatically for this cash/bank account (TASK-051).
    public int? LinkedAccountId { get; set; }
    public Models.Accounting.Account? LinkedAccount { get; set; }
}
