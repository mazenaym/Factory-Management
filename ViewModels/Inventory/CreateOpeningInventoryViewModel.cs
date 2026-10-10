using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Inventory;

public class CreateOpeningInventoryViewModel
{
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired, Range(1, int.MaxValue)]
    public int ItemId { get; set; }
    [BindRequired, EnumDataType(typeof(MaterialStage))]
    public MaterialStage Stage { get; set; }
    [BindRequired, Range(typeof(decimal), "0.001", "999999999")]
    public decimal Quantity { get; set; }
    [BindRequired, Range(typeof(decimal), "0", "999999999")]
    public decimal HistoricalCost { get; set; }
    [BindRequired]
    public DateOnly Date { get; set; } = BusinessClock.Today;
    [StringLength(2000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Notes { get; set; } = "";
}

