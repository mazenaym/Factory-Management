namespace PlasticFactoryManagement.Models.Accounting;
// TASK-052: append-only audit of every fiscal year / period status change (who, when = CreatedBy/CreatedAt UTC, why).
public class PeriodStatusLog : AuditedEntity
{
    public int FiscalYearId { get; set; }
    public FiscalYear FiscalYear { get; set; } = null!;
    // Null for year-level actions.
    public int? FiscalPeriodId { get; set; }
    public FiscalPeriod? FiscalPeriod { get; set; }
    public PeriodAction Action { get; set; }
    public string FromStatus { get; set; } = "";
    public string ToStatus { get; set; } = "";
    public string Reason { get; set; } = "";
    // Closing entry (year close) or its reversal (year reopen).
    public int? JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }
}
