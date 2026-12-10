namespace PlasticFactoryManagement.Models.Finance;
// Immutable movement ledger: positive = money in, negative = money out. Corrections are new Reversal rows.
public class CashTransaction : AuditedEntity
{
    public int CashAccountId { get; set; }
    public CashAccount CashAccount { get; set; } = null!;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public CashTransactionKind Kind { get; set; }
    public string Description { get; set; } = "";
    public int? PaymentId { get; set; }
    public PartyPayment? Payment { get; set; }
    public int? ExpenseId { get; set; }
    public Expense? Expense { get; set; }
    public int? PayrollId { get; set; }
    public Payroll? Payroll { get; set; }
    public int? WorkerAdvanceId { get; set; }
    public WorkerAdvance? WorkerAdvance { get; set; }
    public int? TransferId { get; set; }
    public CashTransfer? Transfer { get; set; }
    public int? ChequeId { get; set; }
    public Cheque? Cheque { get; set; }
    // TASK-059: a Fee movement points at the movement it was charged for (same source links, same account).
    public int? ParentTransactionId { get; set; }
    public CashTransaction? ParentTransaction { get; set; }
    public int? ReversalOfTransactionId { get; set; }
    public CashTransaction? ReversalOf { get; set; }
    public int? ReconciliationId { get; set; }
    public BankReconciliation? Reconciliation { get; set; }
}
