using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Finance;

public enum FinancialCorrectionKind { Expense, WorkerAdvance, AssociationPayment }

public class FinancialCorrection : AuditedEntity
{
    public int? ExpenseId { get; set; }
    public Expense? Expense { get; set; }
    public int? WorkerAdvanceId { get; set; }
    public WorkerAdvance? WorkerAdvance { get; set; }
    public int? AssociationPaymentId { get; set; }
    public AssociationPayment? AssociationPayment { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(1000)]
    public string Reason { get; set; } = "";
}
