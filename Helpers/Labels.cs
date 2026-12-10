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
        "StockCount" => "جرد المخزون",
        "InventoryAdjustment" => "تسوية مخزون",
        "SaleReturn" => "مرتجع مبيعات",
        "PurchaseReturn" => "مرتجع مشتريات",
        "Posted" => "مرحّل",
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
        "PaidLeave" => "إجازة مدفوعة",
        "UnpaidLeave" => "إجازة بدون أجر",
        "Holiday" => "عطلة",
        "Mixed" => "مختلط",
        "SortedRaw" => "خام مفروز",
        "Crushed" => "مجروش",
        "Granulated" => "حبيبات",
        "SellableWaste" => "هالك قابل للبيع",
        "Other" => "أخرى",
        "Cash" => "نقدي",
        "VodafoneCash" => "فودافون كاش",
        "InstaPay" => "إنستا باي",
        "BankTransfer" => "تحويل بنكي",
        "Supplier" => "مورد",
        "Customer" => "عميل",
        _ => value?.ToString() ?? ""
    };

    // Treasury enums share member names with other enums (Cash, Opening), so they have their own labels.
    public static string Treasury(CashAccountType type) => type switch
    {
        CashAccountType.Cash => "خزنة نقدية",
        CashAccountType.Bank => "حساب بنكي",
        CashAccountType.VodafoneCash => "فودافون كاش",
        CashAccountType.InstaPay => "إنستا باي",
        _ => type.ToString()
    };
    // Short channel names (TASK-059): نقدي، بنك، فودافون كاش، إنستا باي، شيك.
    public static string Channel(CashAccountType type) => type switch
    {
        CashAccountType.Cash => "نقدي",
        CashAccountType.Bank => "بنك",
        CashAccountType.VodafoneCash => "فودافون كاش",
        CashAccountType.InstaPay => "إنستا باي",
        _ => type.ToString()
    };
    // Methods a direct payment / receipt form offers (cheques go through the cheque module).
    public static readonly PaymentMethod[] DirectMethods = [PaymentMethod.Cash, PaymentMethod.BankTransfer, PaymentMethod.VodafoneCash, PaymentMethod.InstaPay, PaymentMethod.Other];
    public static string Method(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "نقدي",
        PaymentMethod.BankTransfer => "تحويل بنكي",
        PaymentMethod.VodafoneCash => "فودافون كاش",
        PaymentMethod.InstaPay => "إنستا باي",
        PaymentMethod.Cheque => "شيك",
        _ => "أخرى"
    };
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
        CashTransactionKind.ReturnRefund => "رد / استرداد مرتجع",
        CashTransactionKind.Fee => "رسوم خدمة",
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
        JournalSourceType.InventoryAdjustment => "جرد / تسوية مخزون",
        JournalSourceType.SalesReturn => "مرتجع مبيعات",
        JournalSourceType.PurchaseReturn => "مرتجع مشتريات",
        JournalSourceType.TreasuryFee => "رسوم خدمة خزنة/بنك",
        _ => type.ToString()
    };

    // TASK-055 return labels.
    public static string Returns(ReturnReason reason) => reason switch
    {
        ReturnReason.QualityIssue => "مشكلة جودة",
        ReturnReason.WrongItem => "صنف خاطئ",
        ReturnReason.Excess => "كمية زائدة",
        ReturnReason.DamagedInTransit => "تلف أثناء النقل",
        ReturnReason.CustomerRequest => "طلب الطرف",
        ReturnReason.PriceDispute => "خلاف على السعر",
        ReturnReason.Other => "أخرى",
        _ => reason.ToString()
    };
    public static string Returns(ReturnCondition condition) => condition == ReturnCondition.Good ? "سليم — يعود للمخزون" : "تالف — خسارة";

    // TASK-053 stock control labels.
    public static string Stock(StockCountStatus status) => status switch
    {
        StockCountStatus.Draft => "مسودة",
        StockCountStatus.Posted => "مرحّل",
        StockCountStatus.Cancelled => "ملغى",
        _ => status.ToString()
    };
    public static string Stock(AdjustmentReason reason) => reason switch
    {
        AdjustmentReason.Loss => "فقد",
        AdjustmentReason.Theft => "سرقة",
        AdjustmentReason.Damage => "تلف",
        AdjustmentReason.Evaporation => "تبخر / رطوبة",
        AdjustmentReason.MeasurementError => "خطأ وزن / قياس",
        AdjustmentReason.Found => "زيادة / عثور",
        AdjustmentReason.Other => "أخرى",
        _ => reason.ToString()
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
    // TASK-054 commercial terms labels.
    public static string Commercial(PriceListKind kind) => kind switch
    {
        PriceListKind.Sales => "بيع",
        PriceListKind.Purchase => "شراء",
        _ => kind.ToString()
    };
    public static string Commercial(PriceSource source) => source switch
    {
        PriceSource.List => "من قائمة الأسعار",
        PriceSource.Manual => "سعر يدوي",
        _ => source.ToString()
    };
    public static string Aging(int bucket) => PlasticFactoryManagement.Services.AgingService.Buckets[bucket];

    // TASK-056 quotations, sales orders and purchase orders.
    public static string Order(OrderStatus status) => status switch
    {
        OrderStatus.Draft => "مسودة", OrderStatus.Sent => "مرسل", OrderStatus.Accepted => "مقبول", OrderStatus.Rejected => "مرفوض",
        OrderStatus.Expired => "منتهي", OrderStatus.Converted => "محوّل لأمر بيع", OrderStatus.Confirmed => "مؤكد",
        OrderStatus.PartiallyFulfilled => "منفذ جزئياً", OrderStatus.Fulfilled => "منفذ بالكامل", OrderStatus.Cancelled => "ملغى",
        OrderStatus.Closed => "مغلق", _ => status.ToString()
    };
    public static string OrderChip(OrderStatus status) => status switch
    {
        OrderStatus.Accepted or OrderStatus.Fulfilled or OrderStatus.Converted => "status-success",
        OrderStatus.Rejected or OrderStatus.Cancelled or OrderStatus.Expired => "status-danger",
        OrderStatus.PartiallyFulfilled or OrderStatus.Sent or OrderStatus.Confirmed => "status-warning",
        _ => ""
    };
    public static string Order(OrderKind kind) => kind switch { OrderKind.Quotation => "عروض الأسعار", OrderKind.SalesOrder => "أوامر البيع", _ => "أوامر الشراء" };
    public static string OrderOne(OrderKind kind) => kind switch { OrderKind.Quotation => "عرض سعر", OrderKind.SalesOrder => "أمر بيع", _ => "أمر شراء" };
    public static string OrderRoute(OrderKind kind) => kind switch { OrderKind.Quotation => "Quotations", OrderKind.SalesOrder => "SalesOrders", _ => "PurchaseOrders" };
}
