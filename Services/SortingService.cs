namespace PlasticFactoryManagement.Services;
public class SortingService(MaterialTransformationService materialFlow)
{
    public Task<int> Create(CreateSortingViewModel input) => materialFlow.Create(new MaterialTransformationRequest { Kind = DocumentKind.Sorting, RequestKey = input.RequestKey, Date = input.Date, Notes = input.Notes, Inputs = input.Inputs, Lines = input.Lines, WasteKg = input.WasteKg, WasteReason = input.WasteReason, CostPerKg = input.CostPerKg, OtherDirectCost = input.OtherDirectCost, ProductionStageId = null });
}
