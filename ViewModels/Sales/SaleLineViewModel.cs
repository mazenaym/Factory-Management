using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Sales;
public class SaleLineViewModel
{
    public int ItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    // Historical/internal callers may supply allocations; MVC cannot select cost layers.
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public List<BatchAllocationViewModel> Allocations { get; set; } = [];
    // TASK-054 (appended last so the legacy fingerprint projection keeps its property order).
    [Range(typeof(decimal), "0", "100", ErrorMessage = "نسبة الخصم بين 0 و100")]
    public decimal? DiscountPercent { get; set; }
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "مبلغ الخصم بين 0 و999999999")]
    public decimal DiscountAmount { get; set; }
    // TASK-056: line of the sales order this invoice line fulfils. Omitted from the request fingerprint when empty so old keys replay unchanged.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? SalesOrderLineId { get; set; }
}
