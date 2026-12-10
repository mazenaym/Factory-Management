using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Sales;
// TASK-056: pre-invoice documents (quotation QTN, sales order SO, purchase order PO) share one table (TPH, discriminator "Kind").
// They never touch stock, ledger, cash or the GL; only a posted invoice / receipt does. Quantity "fulfilled" is never stored:
// it is the SUM of the non-cancelled posted document lines linked through DocumentLineOrderLink.
public abstract class OrderHeader : AuditedEntity
{
    [MaxLength(50)]
    public string Number { get; set; } = "";
    public Guid RequestKey { get; set; }
    public DateOnly Date { get; set; }
    public int PartyId { get; set; }
    public Party Party { get; set; } = null!;
    // Orders: promised delivery / receipt date. Quotations: ValidUntil is the last valid day.
    public DateOnly? ExpectedDate { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public int? PaymentTermId { get; set; }
    public PaymentTerm? PaymentTerm { get; set; }
    // Price list the unit prices were taken from (evidence only; later list edits never touch the order).
    public int? PriceListId { get; set; }
    public PriceList? PriceList { get; set; }
    [MaxLength(2000)]
    public string Notes { get; set; } = "";
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    // TASK-054 rules: Total is NET (gross - line discounts - header discount).
    public decimal GrossTotal { get; set; }
    public decimal LineDiscountTotal { get; set; }
    public decimal DocumentDiscountAmount { get; set; }
    public decimal Total { get; set; }
    // Reason of the last reject / cancel / close.
    [MaxLength(1000)]
    public string CloseReason { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = [];
}

public class Quotation : OrderHeader
{
    // Set when the quotation was converted: the sales order created from it.
    public int? ConvertedSalesOrderId { get; set; }
    public SalesOrder? ConvertedSalesOrder { get; set; }
}

public class SalesOrder : OrderHeader
{
    public int? QuotationId { get; set; }
    public Quotation? Quotation { get; set; }
}

public class OrderLine : AuditedEntity
{
    public int OrderId { get; set; }
    public OrderHeader Order { get; set; } = null!;
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal OrderedKg { get; set; }
    public decimal UnitPrice { get; set; }
    // Null when the discount was entered as a fixed amount.
    public decimal? DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal DocumentDiscountShare { get; set; }
    // NET line value (same meaning as MaterialDocumentLine.Total after TASK-054).
    public decimal Total { get; set; }
}

// TASK-056: audit trail of every change of an order or quotation (edits after confirmation need a reason).
public class OrderChangeLog : AuditedEntity
{
    public int OrderId { get; set; }
    public OrderHeader Order { get; set; } = null!;
    public int? OrderLineId { get; set; }
    public OrderLine? OrderLine { get; set; }
    [MaxLength(40)]
    public string Action { get; set; } = "";
    [MaxLength(60)]
    public string Field { get; set; } = "";
    [MaxLength(200)]
    public string OldValue { get; set; } = "";
    [MaxLength(200)]
    public string NewValue { get; set; } = "";
    [MaxLength(1000)]
    public string Reason { get; set; } = "";
}

// TASK-056: keeps SalesOrderLineId / PurchaseOrderLineId of a posted invoice / receipt line in a 1:1 side table, so older schemas
// used by upgrade tests never see new columns on DocumentLine. Exactly one of the two ids is set.
public class DocumentLineOrderLink : AuditedEntity
{
    public int DocumentLineId { get; set; }
    public MaterialDocumentLine DocumentLine { get; set; } = null!;
    public int? SalesOrderLineId { get; set; }
    public OrderLine? SalesOrderLine { get; set; }
    public int? PurchaseOrderLineId { get; set; }
    public OrderLine? PurchaseOrderLine { get; set; }
}

// Single settings row (Id 1, seeded by the migration). A missing row reads as the defaults.
public class OrderSettings : AuditedEntity
{
    // Over-delivery tolerance on every order line, in percent of the ordered quantity (default 0 = never above the order).
    public decimal OverDeliveryTolerancePercent { get; set; }
}
