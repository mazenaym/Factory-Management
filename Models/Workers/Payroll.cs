using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Workers;
public class Payroll : AuditedEntity
{
    public string Number { get; set; } = "";
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public int WorkingDays { get; set; } = 6;
    public bool UsesAttendancePeriod { get; set; }
    public PayrollStatus Status { get; set; }
    public int? PaidFromAccountId { get; set; }
    public CashAccount? PaidFromAccount { get; set; }
    public DateOnly? PaidDate { get; set; }
    public List<PayrollLine> Lines { get; set; } = [];
}
