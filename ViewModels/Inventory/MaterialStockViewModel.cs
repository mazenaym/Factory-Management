namespace PlasticFactoryManagement.ViewModels.Inventory;

public class MaterialStockViewModel
{
    public int ItemId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public MaterialStage Stage { get; set; }
    public bool IsActive { get; set; }
    public decimal Quantity { get; set; }
    public decimal Cost { get; set; }
}

public class MaterialInventoryViewModel
{
    public required MaterialStockViewModel Stock { get; init; }
    public List<MaterialMovementViewModel> Movements { get; init; } = [];
    public List<InventoryBatch> Sources { get; init; } = [];
    public int Page { get; init; } = 1;
}

public class MaterialMovementViewModel
{
    public required MaterialDocument Document { get; init; }
    public decimal Quantity { get; init; }
    public decimal Cost { get; init; }
    public bool IsReversal { get; init; }
}
