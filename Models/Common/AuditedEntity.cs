using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Common;
public abstract class AuditedEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "system";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string UpdatedBy { get; set; } = "system";

    [Timestamp]
    public byte[] Version { get; set; } = [];
}
