using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Orders;

// TASK-056 input of a quotation / sales order / purchase order (create or edit while Draft).
public class OrderFormViewModel
{
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    // Set for edits; the row version comes from the page that was opened.
    public int? Id { get; set; }
    public string? Version { get; set; }
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public int? PartyId { get; set; }
    public DateOnly? ExpectedDate { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public int? PaymentTermId { get; set; }
    public int? PriceListId { get; set; }
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Notes { get; set; } = "";
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "خصم المستند بين 0 و999999999")]
    public decimal DocumentDiscountAmount { get; set; }
    public List<OrderLineInput> Lines { get; set; } = [new()];
}

public class OrderLineInput
{
    // Existing line when editing a Draft.
    public int? Id { get; set; }
    public int ItemId { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "الكمية بين 0 و999999999")]
    public decimal OrderedKg { get; set; }
    // Empty = take the price from the price list (rejected when there is none).
    [Range(typeof(decimal), "0", "999999", ErrorMessage = "السعر بين 0 و999999")]
    public decimal? UnitPrice { get; set; }
    [Range(typeof(decimal), "0", "100", ErrorMessage = "نسبة الخصم بين 0 و100")]
    public decimal? DiscountPercent { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "مبلغ الخصم بين 0 و999999999")]
    public decimal DiscountAmount { get; set; }
}

// Changes allowed on a confirmed order: quantity down to >= fulfilled, price on unfulfilled lines only, expected date.
public class AmendOrderViewModel
{
    [BindRequired]
    public string? Version { get; set; }
    [Required(ErrorMessage = "سبب التعديل مطلوب"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Reason { get; set; } = "";
    public DateOnly? ExpectedDate { get; set; }
    public List<AmendLineInput> Lines { get; set; } = [];
}

public class AmendLineInput
{
    public int LineId { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "الكمية بين 0 و999999999")]
    public decimal OrderedKg { get; set; }
    [Range(typeof(decimal), "0", "999999", ErrorMessage = "السعر بين 0 و999999")]
    public decimal UnitPrice { get; set; }
}

public enum OrderAction { Send, Accept, Reject, Confirm, Cancel, Close }

public class OrderRow
{
    public int Id { get; init; }
    public string Number { get; init; } = "";
    public DateOnly Date { get; init; }
    public string PartyName { get; init; } = "";
    public DateOnly? ExpectedDate { get; init; }
    public DateOnly? ValidUntil { get; init; }
    public OrderStatus Status { get; init; }
    public decimal Total { get; init; }
    public decimal OrderedKg { get; init; }
    public decimal FulfilledKg { get; init; }
    public bool IsLate { get; init; }
    public decimal Percent => OrderedKg > 0 ? Math.Min(100, Math.Round(FulfilledKg / OrderedKg * 100, 0)) : 0;
}

public class OrderListViewModel
{
    public OrderKind Kind { get; init; }
    public List<OrderRow> Rows { get; init; } = [];
    public bool HasNext { get; init; }
    public OrderStatus? Status { get; init; }
}

public class OrderLineView
{
    public int Id { get; init; }
    public int ItemId { get; init; }
    public string ItemName { get; init; } = "";
    public decimal OrderedKg { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal? DiscountPercent { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal Total { get; init; }
    public decimal FulfilledKg { get; init; }
    public decimal RemainingKg => Math.Max(0, OrderedKg - FulfilledKg);
    public decimal Percent => OrderedKg > 0 ? Math.Min(100, Math.Round(FulfilledKg / OrderedKg * 100, 0)) : 0;
    // Sales orders: KG still owed on all open sales orders for this item vs the stock available now (read-only, no reservation).
    public decimal? CommittedKg { get; init; }
    public decimal? AvailableKg { get; init; }
}

public class OrderLinkedDocument
{
    public int Id { get; init; }
    public string Number { get; init; } = "";
    public DateOnly Date { get; init; }
    public DocumentKind Kind { get; init; }
    public DocumentStatus Status { get; init; }
    public decimal Kg { get; init; }
    public decimal Total { get; init; }
}

public class OrderChangeView
{
    public DateTime At { get; init; }
    public string By { get; init; } = "";
    public string Action { get; init; } = "";
    public string Field { get; init; } = "";
    public string ItemName { get; init; } = "";
    public string OldValue { get; init; } = "";
    public string NewValue { get; init; } = "";
    public string Reason { get; init; } = "";
}

public class OrderDetailsViewModel
{
    public required OrderKind Kind { get; init; }
    public required OrderHeader Order { get; init; }
    public List<OrderLineView> Lines { get; init; } = [];
    public List<OrderLinkedDocument> Documents { get; init; } = [];
    public List<OrderChangeView> Changes { get; init; } = [];
    public decimal TolerancePercent { get; init; }
    public decimal OrderedKg => Lines.Sum(x => x.OrderedKg);
    public decimal FulfilledKg => Lines.Sum(x => x.FulfilledKg);
    public decimal RemainingKg => Lines.Sum(x => x.RemainingKg);
    public decimal Percent => OrderedKg > 0 ? Math.Min(100, Math.Round(FulfilledKg / OrderedKg * 100, 0)) : 0;
    public string Version => Convert.ToBase64String(Order.Version);
    public bool IsOrder => Kind != OrderKind.Quotation;
    public bool IsOpen => IsOrder && Order.Status is OrderStatus.Confirmed or OrderStatus.PartiallyFulfilled;
    public bool IsLate => IsOpen && Order.ExpectedDate is { } d && d < BusinessClock.Today;
    // Quotation -> order links.
    public int? LinkedOrderId { get; init; }
    public string LinkedOrderNumber { get; init; } = "";
    public int? QuotationId { get; init; }
    public string QuotationNumber { get; init; } = "";
    public string PartyName => Order.Party?.Name ?? "";
}

// Shown on the invoice / receipt form that was opened from an order.
public class OrderBannerViewModel
{
    public int OrderId { get; init; }
    public OrderKind Kind { get; init; }
    public string Number { get; init; } = "";
    public decimal TolerancePercent { get; init; }
    public List<OrderBannerLine> Lines { get; init; } = [];
}

public class OrderBannerLine
{
    public string ItemName { get; init; } = "";
    public decimal OrderedKg { get; init; }
    public decimal FulfilledKg { get; init; }
    public decimal RemainingKg => Math.Max(0, OrderedKg - FulfilledKg);
}

// Prefill of an invoice / receipt from the remaining quantities of an open order.
public class OrderPrefill
{
    public int OrderId { get; init; }
    public OrderKind Kind { get; init; }
    public string Number { get; init; } = "";
    public int PartyId { get; init; }
    public int? PaymentTermId { get; init; }
    public decimal DocumentDiscountAmount { get; init; }
    public List<OrderPrefillLine> Lines { get; init; } = [];
    public OrderBannerViewModel Banner { get; init; } = new();
}

public class OrderPrefillLine
{
    public int OrderLineId { get; init; }
    public int ItemId { get; init; }
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal? DiscountPercent { get; init; }
    public decimal DiscountAmount { get; init; }
}

public class OrderShortfallRow
{
    public int OrderId { get; init; }
    public string OrderNumber { get; init; } = "";
    public string PartyName { get; init; } = "";
    public DateOnly? ExpectedDate { get; init; }
    public int ItemId { get; init; }
    public string ItemName { get; init; } = "";
    public decimal RemainingKg { get; init; }
    public decimal CoveredKg { get; init; }
    public decimal ShortKg => RemainingKg - CoveredKg;
}

public class OrderShortfallItem
{
    public int ItemId { get; init; }
    public string ItemName { get; init; } = "";
    public decimal CommittedKg { get; init; }
    public decimal AvailableKg { get; init; }
    public decimal ShortKg => Math.Max(0, CommittedKg - AvailableKg);
    public int Orders { get; init; }
}

public class OrderShortfallViewModel
{
    public List<OrderShortfallItem> Items { get; init; } = [];
    public List<OrderShortfallRow> Rows { get; init; } = [];
}

public class OrderDashboardViewModel
{
    public int OpenSalesOrders { get; init; }
    public decimal OpenSalesOrderKg { get; init; }
    public int LateDeliveries { get; init; }
    public int OpenPurchaseOrders { get; init; }
    public decimal OpenPurchaseOrderKg { get; init; }
    public int ExpiringQuotations { get; init; }
}
