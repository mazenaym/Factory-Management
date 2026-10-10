using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Workers;

public class AttendanceCorrection : AuditedEntity
{
    public int AttendanceId { get; set; }
    public Attendance Attendance { get; set; } = null!;
    public AttendanceStatus PreviousStatus { get; set; }
    public AttendanceStatus NewStatus { get; set; }
    public decimal PreviousDayFraction { get; set; }
    public decimal NewDayFraction { get; set; }
    public decimal PreviousOvertimeHours { get; set; }
    public decimal NewOvertimeHours { get; set; }
    public string PreviousNotes { get; set; } = "";
    public string NewNotes { get; set; } = "";
    [MaxLength(1000)]
    public string Reason { get; set; } = "";
    public List<PayrollAttendanceCorrection> PayrollChanges { get; set; } = [];
}
