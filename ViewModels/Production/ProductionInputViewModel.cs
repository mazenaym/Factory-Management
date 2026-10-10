using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Production;
public class ProductionInputViewModel
{
    public int BatchId { get; set; }
    public decimal Quantity { get; set; }
}
