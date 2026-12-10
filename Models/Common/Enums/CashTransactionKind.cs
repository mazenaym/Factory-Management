namespace PlasticFactoryManagement.Models.Common.Enums;
public enum CashTransactionKind
{
    Opening = 1,
    CustomerReceipt = 2,
    SupplierPayment = 3,
    ExpensePayment = 4,
    SalaryPayment = 5,
    AdvancePayment = 6,
    TransferIn = 7,
    TransferOut = 8,
    ChequeCashed = 9,
    Reversal = 10,
    Adjustment = 11,
    ReturnRefund = 12, // TASK-055: refund paid to a customer / received from a supplier for a return
    Fee = 13 // TASK-059: service fee of an account (wallet / InstaPay / bank), linked to its parent movement
}
