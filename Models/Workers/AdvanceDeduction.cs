namespace PlasticFactoryManagement.Models.Workers;
public class AdvanceDeduction : AuditedEntity
{
    public int PayrollLineId { get; set; }
    public PayrollLine PayrollLine { get; set; } = null !;
    public int WorkerAdvanceId { get; set; }
    public WorkerAdvance WorkerAdvance { get; set; } = null !;
    public decimal Amount { get; set; }
}
