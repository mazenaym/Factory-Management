using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Commercial;
public class PriceList : AuditedEntity
{
    [MaxLength(120)]
    public string Name { get; set; } = "";
    public PriceListKind Kind { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public List<PriceListItem> Items { get; set; } = [];
}

// Quantity tier: the active row with the highest MinQuantityKg not above the line quantity applies.
// Rows referenced by posted lines are deactivated, never deleted.
public class PriceListItem : AuditedEntity
{
    public int PriceListId { get; set; }
    public PriceList PriceList { get; set; } = null!;
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal PricePerKg { get; set; }
    public decimal MinQuantityKg { get; set; }
    public bool IsActive { get; set; } = true;
}
