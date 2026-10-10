using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Finance;

/// <summary>Unique evidence of a paid expense already carried in an operation's DirectCost.</summary>
public class ExpenseDirectCostLink : AuditedEntity
{
    public int ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null!;
    [MaxLength(100)] public string CostKey { get; set; } = "";
}
