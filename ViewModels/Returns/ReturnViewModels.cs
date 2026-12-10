using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Returns;

// TASK-055: explicit input for a sales or purchase return. Party, prices and costs always come from the original document.
public class CreateReturnViewModel
{
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired, Range(1, int.MaxValue)]
    public int OriginalDocumentId { get; set; }
    [BindRequired]
    public DateOnly Date { get; set; } = BusinessClock.Today;
    [BindRequired]
    public ReturnReason Reason { get; set; } = ReturnReason.QualityIssue;
    [StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string ReasonText { get; set; } = "";
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "مبلغ الرد بين 0 و999999999")]
    public decimal RefundAmount { get; set; }
    public PaymentMethod RefundMethod { get; set; } = PaymentMethod.Cash;
    public int? RefundCashAccountId { get; set; }
    // TASK-059: charge the account's service fee for the refund movement.
    public bool RefundApplyFee { get; set; }
    public List<ReturnLineInput> Lines { get; set; } = [];
}

public class ReturnLineInput
{
    [Range(1, int.MaxValue)]
    public int OriginalLineId { get; set; }
    // Zero = line not returned (skipped).
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "الكمية بين 0 و999999999")]
    public decimal Quantity { get; set; }
    public ReturnCondition Condition { get; set; } = ReturnCondition.Good;
    [StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Note { get; set; } = "";
}

// Original line shown on the create form with its return limits.
public class ReturnableLineViewModel
{
    public int LineId { get; set; }
    public string ItemName { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Returned { get; set; }
    public decimal Remaining => Quantity - Returned;
    public decimal NetUnitPrice { get; set; }
    // Purchase returns only: the original batch and how much of it is still in stock.
    public string? BatchNumber { get; set; }
    public int? BatchId { get; set; }
    public decimal? BatchAvailableKg { get; set; }
    public decimal Limit => BatchAvailableKg is { } available ? Math.Min(Remaining, available) : Remaining;
}

public class ReturnFormViewModel
{
    public required MaterialDocument Original { get; init; }
    public List<ReturnableLineViewModel> Lines { get; init; } = [];
    public decimal PartyBalance { get; init; }
    public List<CashAccount> Accounts { get; init; } = [];
    public required CreateReturnViewModel Input { get; init; }
}

public class ReturnRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public DocumentKind Kind { get; set; }
    public DocumentStatus Status { get; set; }
    public int PartyId { get; set; }
    public string PartyName { get; set; } = "";
    public int OriginalId { get; set; }
    public string OriginalNumber { get; set; } = "";
    public decimal Kg { get; set; }
    public decimal Total { get; set; }
    public decimal Cost { get; set; }
    public decimal RefundAmount { get; set; }
    public ReturnReason Reason { get; set; }
    public string ReasonText { get; set; } = "";
}

public class ReturnLineRow
{
    public int OriginalLineId { get; set; }
    public string ItemName { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public decimal Cost { get; set; }
    public ReturnCondition Condition { get; set; }
    public string Note { get; set; } = "";
    public List<ReturnAllocationRow> Allocations { get; set; } = [];
}

public record ReturnAllocationRow(int BatchId, string BatchNumber, decimal Quantity, decimal Cost);

public class ReturnDetailsViewModel
{
    public required ReturnRow Header { get; init; }
    public required MaterialDocument Document { get; init; }
    public List<ReturnLineRow> Lines { get; init; } = [];
    public string? RefundAccountName { get; init; }
    public string Version { get; init; } = "";
}

// Returned quantities shown on the original sale / purchase.
public class OriginalReturnsViewModel
{
    public DocumentKind ReturnKind { get; init; }
    public int OriginalId { get; init; }
    public bool CanReturn { get; init; }
    public Dictionary<int, decimal> ReturnedByLine { get; init; } = [];
    public List<ReturnRow> Returns { get; init; } = [];
    public decimal ReturnedValue => Returns.Where(x => x.Status == DocumentStatus.Finalized).Sum(x => x.Total);
}

public class ReturnsReportViewModel
{
    public DocumentKind Kind { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int? PartyId { get; set; }
    public int? ItemId { get; set; }
    public ReturnReason? Reason { get; set; }
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
    public List<ReturnReportRow> Rows { get; set; } = [];
    public decimal OriginalValue { get; set; }
    public decimal ReturnedValue { get; set; }
    public decimal NetValue => OriginalValue - ReturnedValue;
    public decimal ReturnedKg { get; set; }
    public decimal ReturnedCost { get; set; }
    public decimal DamagedCost { get; set; }
    public decimal RefundTotal { get; set; }
    public List<(ReturnReason Reason, int Count, decimal Value)> ByReason { get; set; } = [];
    public List<Party> Parties { get; set; } = [];
    public List<Item> Items { get; set; } = [];
}

public class ReturnReportRow
{
    public int ReturnId { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public string PartyName { get; set; } = "";
    public int OriginalId { get; set; }
    public string OriginalNumber { get; set; } = "";
    public string ItemName { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal Total { get; set; }
    public decimal Cost { get; set; }
    public ReturnCondition Condition { get; set; }
    public ReturnReason Reason { get; set; }
}
