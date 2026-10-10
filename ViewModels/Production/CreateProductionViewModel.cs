using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.ViewModels.Production;
public class CreateProductionViewModel
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public string Notes { get; set; } = "";
    public decimal WasteKg { get; set; }
    public string WasteReason { get; set; } = "";
    public decimal CostPerKg { get; set; }
    public decimal OtherDirectCost { get; set; }
    public List<ProductionInputViewModel> Inputs { get; set; } = [new()];
    public List<ProductionOutputViewModel> Lines { get; set; } = [new()];
    public int? ProductionStageId { get; set; }
}
