namespace PlasticFactoryManagement.Models.Workers;

public class PayrollAttendanceCorrection : AuditedEntity
{
    public int AttendanceCorrectionId { get; set; }
    public AttendanceCorrection AttendanceCorrection { get; set; } = null!;
    public int PayrollLineId { get; set; }
    public PayrollLine PayrollLine { get; set; } = null!;
    public decimal PreviousAbsenceDeduction { get; set; }
    public decimal NewAbsenceDeduction { get; set; }
    public decimal PreviousOvertime { get; set; }
    public decimal NewOvertime { get; set; }
    public decimal PreviousAdvanceDeduction { get; set; }
    public decimal NewAdvanceDeduction { get; set; }
    public decimal PreviousNet { get; set; }
    public decimal NewNet { get; set; }
}
