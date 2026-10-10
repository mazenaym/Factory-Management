namespace PlasticFactoryManagement.Services;
public class ProductionService(MaterialTransformationService materialFlow)
{
    public Task<int> Create(CreateProductionViewModel input) => materialFlow.Create(new MaterialTransformationRequest { Kind = DocumentKind.Production, RequestKey = input.RequestKey, Date = input.Date, Notes = input.Notes, Inputs = input.Inputs, Lines = input.Lines, WasteKg = input.WasteKg, WasteReason = input.WasteReason, CostPerKg = input.CostPerKg, OtherDirectCost = input.OtherDirectCost, ProductionStageId = input.ProductionStageId });
}
