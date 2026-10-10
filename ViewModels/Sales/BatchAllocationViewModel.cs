using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Sales;
public class BatchAllocationViewModel
{
    public int BatchId { get; set; }
    public decimal Quantity { get; set; }
}
