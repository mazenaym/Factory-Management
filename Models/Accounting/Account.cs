using System.ComponentModel.DataAnnotations.Schema;

namespace PlasticFactoryManagement.Models.Accounting;
// Chart of accounts. Only posting (leaf) accounts accept journal lines; header accounts group them.
public class Account : AuditedEntity
{
    public string Code { get; set; } = "";
    public string NameAr { get; set; } = "";
    public AccountType Type { get; set; }
    public int? ParentId { get; set; }
    public Account? Parent { get; set; }
    public bool IsPosting { get; set; }
    public bool IsActive { get; set; } = true;
    // Seeded or system-mapped accounts cannot be deleted, retyped or recoded.
    public bool IsSystem { get; set; }
    [NotMapped] public bool DebitNormal => Type is AccountType.Asset or AccountType.Expense;
}
