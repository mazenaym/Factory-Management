namespace PlasticFactoryManagement.Models.Workers;
public class Worker : AuditedEntity
{
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public decimal WeeklyWage { get; set; }
    public decimal OvertimeRate { get; set; }
    public DateOnly StartDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public string Shift { get; set; } = "";
    public string Code => "EMP-" + Id.ToString("D5");
}
