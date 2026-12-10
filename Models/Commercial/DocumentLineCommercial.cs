namespace PlasticFactoryManagement.Models.Commercial;
// TASK-054: discount and price evidence of one posted sale/purchase line. MaterialDocumentLine.UnitPrice stays the
// entered (gross) price and MaterialDocumentLine.Total becomes the NET line value:
// Total = GrossTotal - DiscountAmount - DocumentDiscountShare. Purchases receive the batch at that net value.
public class DocumentLineCommercial : AuditedEntity
{
    public int DocumentLineId { get; set; }
    public MaterialDocumentLine DocumentLine { get; set; } = null!;
    public decimal GrossTotal { get; set; }
    // Null when the line discount was entered as a fixed amount.
    public decimal? DiscountPercent { get; set; }
    // Resulting line discount amount (2 places).
    public decimal DiscountAmount { get; set; }
    // Share of the header discount (proportional to the line value after its own discount, residual on the last line).
    public decimal DocumentDiscountShare { get; set; }
    public PriceSource PriceSource { get; set; } = PriceSource.Manual;
    public int? PriceListItemId { get; set; }
    public PriceListItem? PriceListItem { get; set; }
    // Snapshot of the list price resolved at posting (null when no list applied). Later list edits never touch it.
    public decimal? ListUnitPrice { get; set; }
}
