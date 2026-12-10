using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Commercial;
// TASK-054: DaysNet 0 = cash. Seeded by migration; terms are deactivated, never deleted (documents keep their term).
public class PaymentTerm : AuditedEntity
{
    [MaxLength(80)]
    public string Name { get; set; } = "";
    public int DaysNet { get; set; }
    public bool IsActive { get; set; } = true;
}
