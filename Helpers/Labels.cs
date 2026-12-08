namespace PlasticFactoryManagement.Helpers;
public static class Labels
{
    public static string Name(object? value) => value?.ToString() switch
    {
        "Purchase" => "الوارد والمشتريات",
        "OpeningBalance" => "رصيد افتتاحي",
        "Sale" => "الصادر والمبيعات",
        "Sorting" => "الفرز",
        "Production" => "التصنيع",
        "Items" => "المواد",
        "Suppliers" => "الموردين",
        "Customers" => "العملاء",
        "Workers" => "العمال",
        "Stages" => "مراحل التصنيع",
        "Categories" => "فئات المصروفات",
        "Expense" => "المصاريف",
        "Attendance" => "الحضور والغياب",
        "Advance" => "السلف",
        "Payroll" => "الأجور",
        "Cheque" => "الشيكات",
        "Association" => "الجمعيات",
        "Inventory" => "المخزون",
        "Waste" => "الهالك",
        "Prices" => "مقارنة الأسعار الشهرية",
        "Balances" => "أرصدة العملاء والموردين",
        "Finalized" => "معتمد",
        "Cancelled" => "ملغى",
        "Draft" => "مسودة",
        "Paid" => "مدفوع",
        "Pending" => "قيد الانتظار",
        "Cashed" => "مصروف",
        "Returned" => "مرتجع",
        "Present" => "حاضر",
        "Absent" => "غائب",
        "PartialDay" => "جزء من اليوم",
        "Mixed" => "مختلط",
        "SortedRaw" => "خام مفروز",
        "Crushed" => "مجروش",
        "Granulated" => "حبيبات",
        "SellableWaste" => "هالك قابل للبيع",
        "Other" => "أخرى",
        "Cash" => "نقدي",
        "BankTransfer" => "تحويل بنكي",
        "Supplier" => "مورد",
        "Customer" => "عميل",
        _ => value?.ToString() ?? ""
    };

    // Treasury enums share member names with other enums (Cash, Opening), so they have their own labels.
    public static string Treasury(CashAccountType type) => type == CashAccountType.Cash ? "خزنة نقدية" : "حساب بنكي";
    public static string Treasury(ReconciliationStatus status) => status == ReconciliationStatus.Draft ? "مسودة" : "معتمدة";
    public static string Treasury(CashTransactionKind kind) => kind switch
    {
        CashTransactionKind.Opening => "رصيد افتتاحي",
        CashTransactionKind.CustomerReceipt => "تحصيل من عميل",
        CashTransactionKind.SupplierPayment => "سداد لمورد",
        CashTransactionKind.ExpensePayment => "مصروف",
        CashTransactionKind.SalaryPayment => "صرف أجور",
        CashTransactionKind.AdvancePayment => "سلفة عامل",
        CashTransactionKind.TransferIn => "تحويل وارد",
        CashTransactionKind.TransferOut => "تحويل صادر",
        CashTransactionKind.ChequeCashed => "صرف شيك",
        CashTransactionKind.Reversal => "عكس / إلغاء",
        CashTransactionKind.Adjustment => "تسوية",
        _ => kind.ToString()
    };

    // TASK-051 accounting labels.
    public static string Accounting(AccountType type) => type switch
    {
        AccountType.Asset => "أصول",
        AccountType.Liability => "خصوم",
        AccountType.Equity => "حقوق ملكية",
        AccountType.Revenue => "إيرادات",
        AccountType.Expense => "مصروفات وتكاليف",
        _ => type.ToString()
    };
    public static string Accounting(JournalStatus status) => status == JournalStatus.Posted ? "مرحل" : "معكوس";
    public static string Journal(JournalSourceType type) => type switch
    {
        JournalSourceType.Opening => "قيد افتتاحي",
        JournalSourceType.Sale => "فاتورة بيع",
        JournalSourceType.Purchase => "فاتورة وارد",
        JournalSourceType.Payment => "سداد / تحصيل",
        JournalSourceType.Cheque => "صرف شيك",
        JournalSourceType.Expense => "مصروف",
        JournalSourceType.PayrollAccrual => "استحقاق أجور",
        JournalSourceType.PayrollPayment => "صرف أجور",
        JournalSourceType.Advance => "سلفة عامل",
        JournalSourceType.Transfer => "تحويل بين الحسابات",
        JournalSourceType.Sorting => "عملية فرز",
        JournalSourceType.Production => "عملية تصنيع",
        JournalSourceType.OpeningInventory => "رصيد مخزون افتتاحي",
        JournalSourceType.PartyOpening => "رصيد افتتاحي لطرف",
        JournalSourceType.CashOpening => "رصيد افتتاحي خزنة/بنك",
        JournalSourceType.Manual => "قيد يدوي",
        JournalSourceType.Reversal => "قيد عكسي",
        JournalSourceType.YearClosing => "قيد إقفال السنة",
        _ => type.ToString()
    };

    // TASK-052 fiscal labels.
    public static string Fiscal(FiscalPeriodStatus status) => status switch
    {
        FiscalPeriodStatus.Open => "مفتوحة",
        FiscalPeriodStatus.Closed => "مقفلة",
        FiscalPeriodStatus.Locked => "مقفلة نهائياً",
        _ => status.ToString()
    };
    public static string Fiscal(FiscalYearStatus status) => status == FiscalYearStatus.Open ? "مفتوحة" : "مقفلة";
    public static string Fiscal(PeriodAction action) => action switch
    {
        PeriodAction.YearCreated => "إنشاء السنة",
        PeriodAction.PeriodClosed => "إقفال فترة",
        PeriodAction.PeriodReopened => "إعادة فتح فترة",
        PeriodAction.PeriodLocked => "إقفال نهائي لفترة",
        PeriodAction.PeriodUnlocked => "فك الإقفال النهائي",
        PeriodAction.YearClosed => "إقفال السنة",
        PeriodAction.YearReopened => "إعادة فتح السنة",
        _ => action.ToString()
    };
}
