namespace PlasticFactoryManagement.Models.Accounting;
// Period-operating expense account for one expense category (TASK-051). No row = the default operating expense account.
// Kept in its own table so the existing ExpenseCategory table is unchanged.
public class ExpenseCategoryAccount : AuditedEntity
{
    public int ExpenseCategoryId { get; set; }
    public ExpenseCategory ExpenseCategory { get; set; } = null!;
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
}
