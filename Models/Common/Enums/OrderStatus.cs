namespace PlasticFactoryManagement.Models.Common.Enums;
// TASK-056: one status column for the three pre-invoice documents; each kind has its own transition table (OrderRules).
public enum OrderKind
{
    Quotation = 1,
    SalesOrder = 2,
    PurchaseOrder = 3
}

public enum OrderStatus
{
    Draft = 1,
    // Quotation only
    Sent = 2,
    Accepted = 3,
    Rejected = 4,
    Expired = 5,
    Converted = 6,
    // Sales / purchase orders only
    Confirmed = 7,
    PartiallyFulfilled = 8,
    Fulfilled = 9,
    Cancelled = 10,
    Closed = 11
}
