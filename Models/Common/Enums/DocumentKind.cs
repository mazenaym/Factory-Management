namespace PlasticFactoryManagement.Models.Common.Enums;
public enum DocumentKind
{
    Purchase,
    Sale,
    Sorting,
    Production,
    OpeningBalance,
    StockCount = 5,          // TASK-053
    InventoryAdjustment = 6, // TASK-053
    SaleReturn = 7,          // TASK-055 sales return (credit note, SRT)
    PurchaseReturn = 8       // TASK-055 purchase return (debit note, PRT)
}
