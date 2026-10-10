using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Inventory;
public class InventoryBatch : AuditedEntity
{
    [MaxLength(50)]
    public string Number { get; set; } = "";
    public int ItemId { get; set; }
    public Item Item { get; set; } = null !;
    public int DocumentLineId { get; set; }
    public MaterialDocumentLine DocumentLine { get; set; } = null !;
    public decimal OriginalKg { get; set; }
    public decimal AvailableKg { get; set; }
    public decimal OriginalCost { get; set; }
    public decimal RemainingCost { get; set; }
    public DateOnly Date { get; set; }
}
