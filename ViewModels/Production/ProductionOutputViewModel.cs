using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Production;
public class ProductionOutputViewModel
{
    public int ItemId { get; set; }
    public decimal Quantity { get; set; }
}
