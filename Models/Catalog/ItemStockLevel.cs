namespace PlasticFactoryManagement.Models.Catalog;
// TASK-053: minimum stock and reorder quantity of an item (KG, 3 places), one row per item (unique ItemId).
// Kept beside Item rather than as Item columns so the Items table schema is unchanged.
// An item is low when its total AvailableKg is AT OR BELOW MinStockKg.
public class ItemStockLevel : AuditedEntity
{
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal? MinStockKg { get; set; }
    public decimal? ReorderKg { get; set; }
}
