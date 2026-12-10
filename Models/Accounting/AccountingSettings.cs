namespace PlasticFactoryManagement.Models.Accounting;
// Single row (seeded by migration). ActivatedOn null = accounting not activated: no journal entries are posted.
public class AccountingSettings : AuditedEntity
{
    public DateOnly? ActivatedOn { get; set; }
    public int? OpeningEntryId { get; set; }
    public int CashParentAccountId { get; set; }
    public int BankParentAccountId { get; set; }
    public int ReceivablesAccountId { get; set; }
    public int PayablesAccountId { get; set; }
    public int InventoryAccountId { get; set; }
    public int CogsAccountId { get; set; }
    public int SalesRevenueAccountId { get; set; }
    public int SalesReturnsAccountId { get; set; }
    public int SalesDiscountsAccountId { get; set; }
    public int PurchaseReturnsAccountId { get; set; }
    public int PurchaseDiscountsAccountId { get; set; }
    public int SalariesExpenseAccountId { get; set; }
    public int OvertimeExpenseAccountId { get; set; }
    public int SalariesPayableAccountId { get; set; }
    public int EmployeeAdvancesAccountId { get; set; }
    public int DirectProductionClearingAccountId { get; set; }
    public int ProductionOverheadAccountId { get; set; }
    public int PeriodOperatingExpenseAccountId { get; set; }
    public int InventoryLossAccountId { get; set; }
    public int InventoryGainAccountId { get; set; }
    public int OpeningEquityAccountId { get; set; }
    public int RetainedEarningsAccountId { get; set; }
    // Seeded for completeness; pending cheques are not posted (see docs/TASK-051.md).
    public int ChequesInHandAccountId { get; set; }
    // TASK-059: parents of the mobile-wallet and InstaPay GL accounts and the expense account of service fees.
    public int MobileWalletsParentAccountId { get; set; }
    public int InstaPayParentAccountId { get; set; }
    public int BankFeesAccountId { get; set; }
}
