using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Sales;
public class SaleLineViewModel
{
    public int ItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public List<BatchAllocationViewModel> Allocations { get; set; } = [];
}
