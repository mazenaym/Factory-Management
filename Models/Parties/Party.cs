using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Parties;
public class Party : AuditedEntity
{
    public PartyKind Kind { get; set; }

    [MaxLength(160)]
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
