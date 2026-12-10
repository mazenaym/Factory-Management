namespace PlasticFactoryManagement.Models.Workers;
public class Attendance : AuditedEntity
{
    public int WorkerId { get; set; }
    public Worker Worker { get; set; } = null !;
    public DateOnly Date { get; set; }
    public AttendanceStatus Status { get; set; }
    public decimal DayFraction { get; set; }
    public decimal OvertimeHours { get; set; }
    public string Notes { get; set; } = "";
    public int LateMinutes { get; set; }
    public decimal Deduction { get; set; }
    public string Shift { get; set; } = "";
}
