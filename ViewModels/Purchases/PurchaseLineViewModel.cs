using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Purchases;
public class PurchaseLineViewModel
{
    public int ItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
