namespace PlasticFactoryManagement.ViewModels.Accounting;

// TASK-052 financial statements (Finance policy). Rows are plain data so the Excel export of TASK-059 can reuse them.
public class StatementFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? PeriodId { get; set; }
    public int? YearId { get; set; }
}

public abstract class StatementViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int? PeriodId { get; set; }
    public int? YearId { get; set; }
    public string RangeLabel { get; set; } = "";
    public DateOnly? ActivatedOn { get; set; }
    public List<FiscalPeriod> Periods { get; set; } = [];
    public List<FiscalYear> Years { get; set; } = [];
}

public record TrialBalanceRow(int AccountId, string Code, string Name, AccountType Type, int Depth, bool IsPosting,
    decimal OpeningDebit, decimal OpeningCredit, decimal MovementDebit, decimal MovementCredit, decimal ClosingDebit, decimal ClosingCredit)
{
    public bool IsZero => OpeningDebit == 0 && OpeningCredit == 0 && MovementDebit == 0 && MovementCredit == 0 && ClosingDebit == 0 && ClosingCredit == 0;
}

public class TrialBalanceViewModel : StatementViewModel
{
    public bool HideZero { get; set; } = true;
    public bool LeafOnly { get; set; }
    public bool ExcludeClosing { get; set; }
    public List<TrialBalanceRow> Rows { get; set; } = [];
    public decimal OpeningDebit { get; set; }
    public decimal OpeningCredit { get; set; }
    public decimal MovementDebit { get; set; }
    public decimal MovementCredit { get; set; }
    public decimal ClosingDebit { get; set; }
    public decimal ClosingCredit { get; set; }
    public bool Balanced => OpeningDebit == OpeningCredit && MovementDebit == MovementCredit && ClosingDebit == ClosingCredit;
}

public record IncomeRow(int AccountId, string Code, string Name, decimal Amount, decimal? Compare);

public class StatementSection
{
    public string Title { get; set; } = "";
    public List<IncomeRow> Rows { get; set; } = [];
    public decimal Total => Rows.Sum(x => x.Amount);
    public decimal CompareTotal => Rows.Sum(x => x.Compare ?? 0);
}

public class IncomeStatementViewModel : StatementViewModel
{
    // none | previous | lastYear
    public string Compare { get; set; } = "previous";
    public DateOnly? CompareFrom { get; set; }
    public DateOnly? CompareTo { get; set; }
    public StatementSection Sales { get; set; } = new() { Title = "المبيعات" };
    public StatementSection SalesDeductions { get; set; } = new() { Title = "مردودات وخصومات المبيعات" };
    public StatementSection CostOfSales { get; set; } = new() { Title = "تكلفة المبيعات" };
    public StatementSection OtherRevenue { get; set; } = new() { Title = "إيرادات أخرى" };
    public StatementSection Operating { get; set; } = new() { Title = "المصروفات التشغيلية" };
    public decimal NetSales => Sales.Total - SalesDeductions.Total;
    public decimal CompareNetSales => Sales.CompareTotal - SalesDeductions.CompareTotal;
    public decimal GrossProfit => NetSales - CostOfSales.Total;
    public decimal CompareGrossProfit => CompareNetSales - CostOfSales.CompareTotal;
    public decimal NetProfit => GrossProfit + OtherRevenue.Total - Operating.Total;
    public decimal CompareNetProfit => CompareGrossProfit + OtherRevenue.CompareTotal - Operating.CompareTotal;
    public bool HasCompare => CompareFrom != null;
}

public record BalanceRow(int AccountId, string Code, string Name, int Depth, bool IsPosting, decimal Amount);

public class BalanceSheetViewModel
{
    public DateOnly AsOf { get; set; }
    public DateOnly? ActivatedOn { get; set; }
    public List<BalanceRow> Assets { get; set; } = [];
    public List<BalanceRow> Liabilities { get; set; } = [];
    public List<BalanceRow> Equity { get; set; } = [];
    public decimal TotalAssets { get; set; }
    public decimal TotalLiabilities { get; set; }
    public decimal TotalEquity { get; set; }
    // Revenue and expense balances not yet closed into retained earnings.
    public decimal CurrentProfit { get; set; }
    public DateOnly ProfitSince { get; set; }
    public decimal Difference => TotalAssets - (TotalLiabilities + TotalEquity + CurrentProfit);
    public bool Balanced => Difference == 0;
}

public class GeneralLedgerReportViewModel : StatementViewModel
{
    public string? Prefix { get; set; }
    public int Page { get; set; } = 1;
    public int TotalAccounts { get; set; }
    public List<LedgerAccountSection> Sections { get; set; } = [];
}

public class LedgerAccountSection
{
    public int AccountId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Opening { get; set; }
    public decimal Closing { get; set; }
    public List<LedgerRow> Rows { get; set; } = [];
}

public record ConsistencyItem(string Label, decimal Amount);

public class ProfitConsistencyViewModel : StatementViewModel
{
    public decimal GlRevenue { get; set; }
    public decimal GlCogs { get; set; }
    public decimal GlGross => GlRevenue - GlCogs;
    public decimal OperationalRevenue { get; set; }
    public decimal OperationalCogs { get; set; }
    public decimal OperationalGross => OperationalRevenue - OperationalCogs;
    public decimal IncomeStatementGross { get; set; }
    public decimal IncomeStatementNet { get; set; }
    public List<ConsistencyItem> Items { get; set; } = [];
    public decimal Residual => OperationalGross - (GlGross + Items.Sum(x => x.Amount));
}

public class FinanceSnapshot
{
    public string PeriodName { get; set; } = "";
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public decimal NetProfit { get; set; }
    public decimal Cash { get; set; }
}
