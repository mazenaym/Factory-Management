using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Accounting;
using Account = PlasticFactoryManagement.Models.Accounting.Account;

public record AccountNode(int Id, string Code, string NameAr, AccountType Type, int? ParentId, bool IsPosting, bool IsActive, bool IsSystem, int Depth, decimal Balance);

public class ChartViewModel
{
    public List<AccountNode> Accounts { get; set; } = [];
    public DateOnly? ActivatedOn { get; set; }
}

public class AccountFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "كود الحساب مطلوب"), StringLength(20, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً"), RegularExpression("^[0-9]+$", ErrorMessage = "الكود أرقام فقط")]
    public string Code { get; set; } = "";
    [Required(ErrorMessage = "اسم الحساب مطلوب"), StringLength(200, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string NameAr { get; set; } = "";
    public AccountType Type { get; set; } = AccountType.Expense;
    public int? ParentId { get; set; }
    public bool IsPosting { get; set; } = true;
    public string Version { get; set; } = "";
    [BindNever] public bool IsSystem { get; set; }
    [BindNever] public bool HasLines { get; set; }
}

public record MappingField(string Property, string Label, AccountType[] Types, bool Header = false);

public class AccountingSettingsViewModel
{
    public Dictionary<string, int> Mappings { get; set; } = [];
    public Dictionary<int, int?> CategoryAccounts { get; set; } = [];
    public string Version { get; set; } = "";
    [BindNever] public List<MappingField> Fields { get; set; } = [];
    [BindNever] public List<Account> Accounts { get; set; } = [];
    [BindNever] public List<ExpenseCategory> Categories { get; set; } = [];
    [BindNever] public DateOnly? ActivatedOn { get; set; }
}

public record PreviewLine(string Code, string Account, string Party, decimal Debit, decimal Credit);

public class ActivationViewModel
{
    [BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
    public bool Confirm { get; set; }
    [BindNever] public DateOnly? ActivatedOn { get; set; }
    [BindNever] public DateOnly? EarliestDate { get; set; }
    [BindNever] public List<PreviewLine> Lines { get; set; } = [];
    [BindNever] public bool CanDeactivate { get; set; }
    [BindNever] public int? OpeningEntryId { get; set; }
}

public class JournalFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public JournalSourceType? Source { get; set; }
    public int? AccountId { get; set; }
    public int? PartyId { get; set; }
    public string? Number { get; set; }
    public int Page { get; set; } = 1;
}

public record JournalRow(int Id, string Number, DateOnly Date, string Description, JournalSourceType SourceType, JournalSourceType? OriginalSourceType, JournalStatus Status, decimal Total);

public class JournalListViewModel
{
    public JournalFilter Filter { get; set; } = new();
    public List<JournalRow> Rows { get; set; } = [];
    public List<Account> Accounts { get; set; } = [];
    public List<Party> Parties { get; set; } = [];
}

public record EntryLineRow(string Code, string Account, string? Party, int? PartyId, decimal Debit, decimal Credit, string Description, int AccountId);

public class JournalEntryViewModel
{
    public JournalEntry Entry { get; set; } = null!;
    public List<EntryLineRow> Lines { get; set; } = [];
    public string? SourceUrl { get; set; }
    public string SourceLabel { get; set; } = "";
    public JournalEntry? ReversedBy { get; set; }
    public string? ReversalOfNumber { get; set; }
}

public class ManualLineInput
{
    public int AccountId { get; set; }
    [Range(0, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")] public decimal Debit { get; set; }
    [Range(0, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")] public decimal Credit { get; set; }
    public int? PartyId { get; set; }
    [StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string? Description { get; set; }
}

public class ManualEntryViewModel
{
    [BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
    [Required(ErrorMessage = "البيان مطلوب"), StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Description { get; set; } = "";
    public List<ManualLineInput> Lines { get; set; } = [new(), new()];
    [BindNever] public List<Account> Accounts { get; set; } = [];
    [BindNever] public List<Party> Parties { get; set; } = [];
}

public class ReverseEntryViewModel
{
    [BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
    public int Id { get; set; }
    [BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
    [Required(ErrorMessage = "سبب العكس مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Reason { get; set; } = "";
}

public record LedgerRow(int EntryId, string Number, DateOnly Date, string Description, string? Party, decimal Debit, decimal Credit, decimal Balance, string? SourceUrl, string SourceLabel);

public class GeneralLedgerViewModel
{
    public Account? Account { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal ClosingBalance { get; set; }
    public decimal TotalDebit => Rows.Sum(x => x.Debit);
    public decimal TotalCredit => Rows.Sum(x => x.Credit);
    public List<LedgerRow> Rows { get; set; } = [];
    public List<Account> Accounts { get; set; } = [];
}

public record IntegrityCheck(string Name, decimal Ledger, decimal Operational, string? Url)
{
    public decimal Difference => Ledger - Operational;
}

public class IntegrityViewModel
{
    public DateOnly? ActivatedOn { get; set; }
    public List<IntegrityCheck> Checks { get; set; } = [];
    public List<string> UnbalancedEntries { get; set; } = [];
    public bool Ok => Checks.All(x => x.Difference == 0) && UnbalancedEntries.Count == 0;
}
