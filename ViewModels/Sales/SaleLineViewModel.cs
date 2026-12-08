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
}
