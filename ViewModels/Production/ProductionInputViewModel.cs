using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Production;
public class ProductionInputViewModel
{
    public int ItemId { get; set; }
    // Retained for internal replay/regression callers; web forms always choose a material.
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public int BatchId { get; set; }
    public decimal Quantity { get; set; }
}
