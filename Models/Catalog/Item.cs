using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Catalog;
public class Item : AuditedEntity
{
    [MaxLength(40)]
    public string Code { get; set; } = "";

    [MaxLength(160)]
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public MaterialStage Stage { get; set; }
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = "";
}
