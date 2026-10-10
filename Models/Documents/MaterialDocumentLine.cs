using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Documents;
public class MaterialDocumentLine : AuditedEntity
{
    public int DocumentId { get; set; }
    public MaterialDocument Document { get; set; } = null !;
    public int ItemId { get; set; }
    public Item Item { get; set; } = null !;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public List<SalesBatchAllocation> Allocations { get; set; } = [];
}
