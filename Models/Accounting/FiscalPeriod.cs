namespace PlasticFactoryManagement.Models.Accounting;
// TASK-052: one calendar month of a fiscal year. Postings are accepted only while the period is Open.
// Closed = closed by Finance, can be reopened by Admin with a reason. Locked = sealed (year closed or locked by Admin).
public class FiscalPeriod : AuditedEntity
{
    public int FiscalYearId { get; set; }
    public FiscalYear FiscalYear { get; set; } = null!;
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public FiscalPeriodStatus Status { get; set; } = FiscalPeriodStatus.Open;
    public DateTime? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}
