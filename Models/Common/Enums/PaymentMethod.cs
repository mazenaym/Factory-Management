namespace PlasticFactoryManagement.Models.Common.Enums;
// Stored as int; append only. TASK-059 appended VodafoneCash and InstaPay (see TreasuryService.AccountTypesFor for the single mapping rule).
public enum PaymentMethod
{
    Cash,
    BankTransfer,
    Other,
    Cheque,
    VodafoneCash,
    InstaPay
}
