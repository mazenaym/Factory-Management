namespace PlasticFactoryManagement.ViewModels.Accounting;

// TASK-052 fiscal years and period closing.
public class FiscalIndexViewModel
{
    public DateOnly? ActivatedOn { get; set; }
    public List<FiscalYearRow> Years { get; set; } = [];
    public FiscalYear? Year { get; set; }
    public List<FiscalPeriod> Periods { get; set; } = [];
    public List<PeriodLogRow> Log { get; set; } = [];
    public string? ClosingEntryNumber { get; set; }
}

public record FiscalYearRow(int Id, string Name, DateOnly StartDate, DateOnly EndDate, FiscalYearStatus Status, int OpenPeriods, int? ClosingEntryId);
public record PeriodLogRow(DateTime At, string By, string? Period, PeriodAction Action, string FromStatus, string ToStatus, string Reason, int? EntryId);

// Explicit input models (no over-posting).
public class PeriodReasonInput
{
    public int Id { get; set; }
    public string? Reason { get; set; }
}

public class YearCloseInput
{
    public int Id { get; set; }
    public Guid RequestKey { get; set; }
    public bool Confirm { get; set; }
    public string? Reason { get; set; }
}

public class YearClosePreviewViewModel
{
    public FiscalYear Year { get; set; } = null!;
    public List<(string Text, bool Ok)> Checks { get; set; } = [];
    public List<ClosingLine> Lines { get; set; } = [];
    public string RetainedEarnings { get; set; } = "";
    public decimal NetProfit { get; set; }
    public bool CanClose => Checks.All(x => x.Ok);
    public Guid RequestKey { get; set; } = Guid.NewGuid();
}

public record ClosingLine(int AccountId, string Code, string Name, AccountType Type, decimal Balance);
