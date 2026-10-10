namespace PlasticFactoryManagement.Models.Workers;
public class PayrollLine : AuditedEntity
{
    public int PayrollId { get; set; }
    public Payroll Payroll { get; set; } = null !;
    public int WorkerId { get; set; }
    public Worker Worker { get; set; } = null !;
    public decimal BaseWage { get; set; }
    public decimal DailyWage { get; set; }
    public int PresentDays { get; set; }
    public int AbsentDays { get; set; }
    public int UnrecordedDays { get; set; }
    public int PartialDays { get; set; }
    public decimal PaidDayFraction { get; set; }
    public decimal OvertimeRate { get; set; }
    public decimal AbsenceDeduction { get; set; }
    public decimal Overtime { get; set; }
    public decimal AdvanceDeduction { get; set; }
    public decimal Adjustment { get; set; }
    public string AdjustmentReason { get; set; } = "";
    public decimal Net { get; set; }
}
