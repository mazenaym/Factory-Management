namespace PlasticFactoryManagement.Models.Common.Enums;
// Stored as int; never renumber. Each automatic source type has its own id space (SourceId).
public enum JournalSourceType
{
    Opening = 1,          // cutover opening entry (SourceId null)
    Sale = 2,             // MaterialDocument id
    Purchase = 3,         // MaterialDocument id
    Payment = 4,          // PartyPayment id
    Cheque = 5,           // Cheque id (posted when cashed)
    Expense = 6,          // Expense id
    PayrollAccrual = 7,   // Payroll id (finalized)
    PayrollPayment = 8,   // Payroll id (paid)
    Advance = 9,          // WorkerAdvance id
    Transfer = 10,        // CashTransfer id
    Sorting = 11,         // MaterialDocument id
    Production = 12,      // MaterialDocument id
    OpeningInventory = 13,// MaterialDocument id (OPN)
    PartyOpening = 14,    // Party id
    CashOpening = 15,     // CashTransaction id
    Manual = 16,          // SourceId null
    Reversal = 17,        // OriginalSourceType + SourceId name the reversed source
    YearClosing = 18,     // TASK-052 year-end closing (SourceId null; FiscalYear.ClosingEntryId links it)
    InventoryAdjustment = 19,// TASK-053 stock count / manual adjustment (MaterialDocument id)
    SalesReturn = 20,     // TASK-055 sales return (MaterialDocument id)
    PurchaseReturn = 21,  // TASK-055 purchase return (MaterialDocument id)
    TreasuryFee = 22      // TASK-059 service fee (fee CashTransaction id)
}
