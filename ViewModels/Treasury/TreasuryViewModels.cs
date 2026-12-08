using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Treasury;

public class CashAccountFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "اسم الحساب مطلوب"), StringLength(150, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Name { get; set; } = "";
    public CashAccountType Type { get; set; } = CashAccountType.Cash;
    [StringLength(150, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string BankName { get; set; } = "";
    [StringLength(50, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string AccountReference { get; set; } = "";
    public bool AllowNegative { get; set; }
    public bool IsDefault { get; set; }
    public string Version { get; set; } = "";
    [BindNever] public bool HasMovements { get; set; }
}

public class OpeningBalanceViewModel
{
    [BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
    public int CashAccountId { get; set; }
    [BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
    [Range(-999999999, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")] public decimal Amount { get; set; }
    [StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Notes { get; set; } = "";
}

public class CreateTransferViewModel
{
    [BindRequired] public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired] public DateOnly Date { get; set; } = BusinessClock.Today;
    public int FromAccountId { get; set; }
    public int ToAccountId { get; set; }
    [Range(0.01, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")] public decimal Amount { get; set; }
    [StringLength(200, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Reference { get; set; } = "";
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Notes { get; set; } = "";
}

public record CashAccountBalance(int Id, string Name, CashAccountType Type, string BankName, string AccountReference, bool IsActive, bool AllowNegative, bool IsDefault, decimal Balance);

public class TreasuryIndexViewModel
{
    public List<CashAccountBalance> Accounts { get; set; } = [];
    public decimal CashTotal => Accounts.Where(x => x.Type == CashAccountType.Cash).Sum(x => x.Balance);
    public decimal BankTotal => Accounts.Where(x => x.Type == CashAccountType.Bank).Sum(x => x.Balance);
    public decimal Total => CashTotal + BankTotal;
}

public record StatementRow(int Id, DateOnly Date, CashTransactionKind Kind, string Description, decimal In, decimal Out, decimal Balance, string? SourceUrl, string SourceLabel, bool Reversed, bool Cleared);

public class AccountStatementViewModel
{
    public CashAccount Account { get; set; } = null!;
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal ClosingBalance { get; set; }
    public decimal TotalIn => Rows.Sum(x => x.In);
    public decimal TotalOut => Rows.Sum(x => x.Out);
    public List<StatementRow> Rows { get; set; } = [];
}

public record DailyKindTotal(CashTransactionKind Kind, decimal In, decimal Out, int Count);
public record DailyAccountTotal(string Account, decimal In, decimal Out);

public class DailyCashSummaryViewModel
{
    public DateOnly Date { get; set; }
    public List<DailyKindTotal> Kinds { get; set; } = [];
    public List<DailyAccountTotal> Accounts { get; set; } = [];
    public decimal TotalIn => Kinds.Sum(x => x.In);
    public decimal TotalOut => Kinds.Sum(x => x.Out);
}

public class StartReconciliationViewModel
{
    public int CashAccountId { get; set; }
    [BindRequired] public DateOnly StatementDate { get; set; } = BusinessClock.Today;
    [Range(-999999999, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")] public decimal StatementEndingBalance { get; set; }
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")] public string Notes { get; set; } = "";
}

public record ReconciliationItem(int Id, DateOnly Date, CashTransactionKind Kind, string Description, decimal Amount, bool Cleared, bool Locked, int? PairId, string? SourceUrl);

public class ReconciliationViewModel
{
    public BankReconciliation Reconciliation { get; set; } = null!;
    public decimal BookBalance { get; set; }
    public decimal ClearedBalance { get; set; }
    public decimal Difference => Reconciliation.StatementEndingBalance - ClearedBalance;
    public List<ReconciliationItem> Items { get; set; } = [];
    public List<ReconciliationItem> Uncleared => Items.Where(x => !x.Cleared).ToList();
}
