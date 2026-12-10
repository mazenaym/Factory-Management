namespace PlasticFactoryManagement.Models.Finance;
public class CashAccount : AuditedEntity
{
    public string Name { get; set; } = "";
    public CashAccountType Type { get; set; }
    public string BankName { get; set; } = "";
    // Free text label only (e.g. last 4 digits); never a full account or card number.
    public string AccountReference { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool AllowNegative { get; set; }
    public bool IsDefaultForCash { get; set; }
    public bool IsDefaultForBank { get; set; }
    // TASK-059: defaults of the new channels (one default per account type; see CashAccount.IsDefaultFor).
    public bool IsDefaultForVodafoneCash { get; set; }
    public bool IsDefaultForInstaPay { get; set; }
    // TASK-059: provider label for wallets / InstaPay (e.g. Vodafone, bank behind the IPA). BankName stays for bank accounts.
    public string ProviderName { get; set; } = "";
    // Informational limits only (a warning on the treasury screens, never a block).
    public decimal? DailyLimit { get; set; }
    public decimal? MonthlyLimit { get; set; }
    // Optional service fee for wallet / InstaPay / bank accounts: Percent% of the movement plus a fixed amount.
    public decimal? FeePercent { get; set; }
    public decimal? FixedFee { get; set; }
    // Cached SUM(CashTransaction.Amount); changed only inside posting transactions.
    public decimal CurrentBalance { get; set; }
    // General-ledger account created automatically for this cash/bank account (TASK-051).
    public int? LinkedAccountId { get; set; }
    public Models.Accounting.Account? LinkedAccount { get; set; }

    public bool IsDefault => IsDefaultForCash || IsDefaultForBank || IsDefaultForVodafoneCash || IsDefaultForInstaPay;
    public bool IsDefaultFor(CashAccountType type) => type switch
    {
        CashAccountType.Cash => IsDefaultForCash,
        CashAccountType.Bank => IsDefaultForBank,
        CashAccountType.VodafoneCash => IsDefaultForVodafoneCash,
        _ => IsDefaultForInstaPay
    };
    public void SetDefaultFor(CashAccountType type, bool value)
    {
        IsDefaultForCash = type == CashAccountType.Cash && value;
        IsDefaultForBank = type == CashAccountType.Bank && value;
        IsDefaultForVodafoneCash = type == CashAccountType.VodafoneCash && value;
        IsDefaultForInstaPay = type == CashAccountType.InstaPay && value;
    }
    public bool SupportsFee => Type != CashAccountType.Cash;
}
