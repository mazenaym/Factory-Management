using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Sales;
public class CreateSaleViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public int? CustomerId { get; set; }

    [Range(0, 999999999, ErrorMessage = "القيمة يجب أن تكون بين {1} و{2}")]
    public decimal Paid { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    // TASK-059: account the amount paid now goes to (empty = default of the method type) and the optional service fee.
    public int? PaymentAccountId { get; set; }
    public bool PaymentApplyFee { get; set; }
    public List<SaleLineViewModel> Lines { get; set; } = [new()];
    // TASK-054 commercial terms. Optional: forms without them keep their original request fingerprint.
    public int? PaymentTermId { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "خصم الفاتورة بين 0 و999999999")]
    public decimal DocumentDiscountAmount { get; set; }
    // Required only when the sale exceeds the customer's credit limit or overdue rule (Admin/Owner confirmation).
    [StringLength(500, ErrorMessage = "سبب التجاوز حتى 500 حرف")]
    public string CreditOverrideReason { get; set; } = "";
    public bool HasCommercialTerms => PaymentTermId.HasValue || DocumentDiscountAmount != 0 || !string.IsNullOrWhiteSpace(CreditOverrideReason) || Lines.Any(x => x.DiscountPercent.HasValue || x.DiscountAmount != 0 || x.SalesOrderLineId.HasValue);
}

