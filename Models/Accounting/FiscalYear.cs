namespace PlasticFactoryManagement.Models.Accounting;
// TASK-052: a fiscal year of contiguous monthly periods. Years never overlap and leave no gaps
// (a new year starts the day after the previous one ends). Closing posts one entry into retained earnings.
public class FiscalYear : AuditedEntity
{
    public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public FiscalYearStatus Status { get; set; } = FiscalYearStatus.Open;
    public DateTime? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
    // The live year-end closing entry (null while open, or when the year had no revenue/expense balance).
    public int? ClosingEntryId { get; set; }
    public JournalEntry? ClosingEntry { get; set; }
    public List<FiscalPeriod> Periods { get; set; } = [];
}
