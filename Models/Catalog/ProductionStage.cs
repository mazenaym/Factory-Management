using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Catalog;
public class ProductionStage : AuditedEntity
{
    [MaxLength(100)]
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
