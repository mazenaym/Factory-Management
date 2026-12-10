namespace PlasticFactoryManagement.Helpers;
public static class DocumentLinks
{
    public static string Details(MaterialDocument document) => document.Kind == DocumentKind.OpeningBalance
        ? "/Inventory/OpeningDetails/" + document.Id
        : "/" + (document.Kind switch
    {
        DocumentKind.Purchase => "Purchases",
        DocumentKind.Sale => "Sales",
        DocumentKind.Sorting => "Sorting",
        DocumentKind.Production => "Production",
        DocumentKind.SaleReturn => "SalesReturns",
        DocumentKind.PurchaseReturn => "PurchaseReturns",
        _ => throw new ArgumentOutOfRangeException()}) + "/Details/" + document.Id;
    public static string Party(Party party) => "/" + (party.Kind == PartyKind.Supplier ? "Suppliers" : "Customers") + "/Details/" + party.Id;
}
