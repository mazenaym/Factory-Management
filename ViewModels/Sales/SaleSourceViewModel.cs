namespace PlasticFactoryManagement.ViewModels.Sales;
public class SaleSourceViewModel
{
    public int SourceBatchId { get; init; }
    public string BatchNumber { get; init; } = "";
    public string PurchaseNumber { get; init; } = "";
    public DocumentKind OriginKind { get; init; }
    public string SupplierName { get; init; } = "";
    public decimal SoldKg { get; init; }
}
