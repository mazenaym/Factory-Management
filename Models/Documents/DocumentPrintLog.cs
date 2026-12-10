using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Documents;
// TASK-058: one row per printed / downloaded official PDF. PrintNumber is the "طبعة" stamped on that copy.
public class DocumentPrintLog : AuditedEntity
{
    [MaxLength(40)] public string DocumentType { get; set; } = "";
    public int DocumentId { get; set; }
    [MaxLength(80)] public string DocumentNumber { get; set; } = "";
    [MaxLength(256)] public string UserName { get; set; } = "";
    public DateTime PrintedAtUtc { get; set; } = DateTime.UtcNow;
    public int PrintNumber { get; set; }
    public bool IsDownload { get; set; }
}
