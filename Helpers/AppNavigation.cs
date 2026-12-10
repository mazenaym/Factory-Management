namespace PlasticFactoryManagement.Helpers;

/// <summary>
/// TASK-060: one navigation model for the sidebar, the Ctrl+K command palette and the "+ جديد" menu,
/// so every screen is reachable from one place in at most two clicks. Presentation only: it lists
/// existing GET routes and never adds endpoints.
/// </summary>
public static class AppNavigation
{
    public sealed record Link(string Href, string Label, string Icon, string[]? Keywords = null);
    public sealed record Group(string Key, string Label, string Icon, Link[] Links);

    public static readonly Group[] FinanceGroups =
    [
        new("production", "الإنتاج", "factory", [
            new("/Operations", "لوحة التشغيل", "factory", ["تشغيل", "دفعات"]),
            new("/Sorting", "سجل الفرز", "filter", ["فرز"]),
            new("/Production", "أوامر التشغيل", "factory", ["انتاج", "إنتاج", "كسارة", "خرازة"]),
            new("/ProductionStages", "مراحل الإنتاج", "settings", ["مراحل"]),
        ]),
        new("inventory", "المخزون", "box", [
            new("/Inventory", "أرصدة المخزون", "box", ["مخزن", "رصيد", "دفعة"]),
            new("/StockAlerts", "نواقص المخزون", "alert", ["حد الطلب", "نواقص", "حد أدنى"]),
            new("/StockCounts", "جرد المخزون", "check", ["جرد"]),
            new("/InventoryAdjustments", "تسويات المخزون", "scale", ["تسوية", "هالك"]),
            new("/Items", "الأصناف", "box", ["مواد", "صنف", "خامات"]),
            new("/Inventory/Opening", "رصيد مخزون افتتاحي", "box", ["افتتاحي"]),
        ]),
        new("sales", "المبيعات", "out", [
            new("/Sales", "فواتير البيع", "out", ["صادر", "بيع", "فاتورة"]),
            new("/SalesOrders", "أوامر البيع", "out", ["طلبيات", "أمر بيع"]),
            new("/Quotations", "عروض الأسعار", "out", ["عرض سعر"]),
            new("/SalesReturns", "مرتجعات البيع", "arrow", ["مرتجع"]),
            new("/Customers", "العملاء", "users", ["عميل", "زبون"]),
            new("/PriceLists", "قوائم الأسعار", "money", ["سعر", "أسعار"]),
        ]),
        new("purchases", "المشتريات", "in", [
            new("/Purchases", "فواتير الشراء", "in", ["وارد", "شراء", "فاتورة"]),
            new("/PurchaseOrders", "أوامر الشراء", "in", ["أمر شراء"]),
            new("/PurchaseReturns", "مرتجعات الشراء", "arrow", ["مرتجع"]),
            new("/Suppliers", "الموردين", "users", ["مورد"]),
        ]),
        new("treasury", "الخزينة", "wallet", [
            new("/Treasury", "الخزائن والبنوك", "wallet", ["خزنة", "بنك", "رصيد", "محفظة"]),
            new("/Treasury/Daily", "ملخص اليوم", "calendar", ["يومية"]),
            new("/Treasury/Movements", "حركة الخزينة", "trend", ["حركة"]),
            new("/Payments/Pay", "سند قبض / صرف", "money", ["تحصيل", "سداد", "دفع", "قبض"]),
            new("/Treasury/Transfer", "تحويل بين الحسابات", "arrow", ["تحويل"]),
            new("/Cheques", "الشيكات", "money", ["شيك"]),
            new("/Reconciliations", "التسوية البنكية", "check", ["تسوية"]),
        ]),
        new("accounts", "الحسابات", "chart", [
            new("/Accounts", "أرصدة العملاء والموردين", "users", ["كشف حساب", "مديونية"]),
            new("/Expenses", "المصروفات", "money", ["مصروف"]),
            new("/CommercialTerms/Aging", "أعمار الديون", "calendar", ["متأخرات", "آجل"]),
            new("/Accounting", "المحاسبة العامة", "chart", ["قيود", "دليل الحسابات"]),
            new("/Accounting/Journal", "دفتر اليومية", "chart", ["قيد"]),
            new("/Associations", "الجمعيات", "users", ["جمعية"]),
            new("/Fiscal", "السنوات المالية", "calendar", ["إقفال", "فترة"]),
        ]),
        new("workers", "العمال", "users", [
            new("/Workers", "العمال", "users", ["عامل", "موظف"]),
            new("/Attendance/Day", "حضور اليوم", "check", ["حضور", "غياب"]),
            new("/Payroll", "الأجور", "money", ["مرتبات", "رواتب"]),
            new("/WorkerAdvances", "السلف", "money", ["سلفة"]),
        ]),
        new("reports", "التقارير", "chart", [
            new("/Reports", "التقارير التشغيلية", "chart", ["تقرير"]),
            new("/Reports/Profitability", "الربحية", "trend", ["ربح", "أرباح"]),
            new("/FinancialReports/TrialBalance", "ميزان المراجعة", "scale", ["ميزان"]),
            new("/FinancialReports/IncomeStatement", "قائمة الدخل", "trend", ["أرباح وخسائر"]),
            new("/FinancialReports/BalanceSheet", "الميزانية العمومية", "chart", ["مركز مالي"]),
        ]),
        new("settings", "الإعدادات", "settings", [
            new("/CompanySettings", "بيانات الشركة والطباعة", "settings", ["شعار", "لوجو", "طباعة"]),
            new("/Accounting/Settings", "إعدادات المحاسبة", "settings", ["ربط الحسابات"]),
            new("/ExpenseCategories", "تصنيفات المصروفات", "settings", ["تصنيف"]),
            new("/CommercialTerms", "شروط البيع والائتمان", "settings", ["حد ائتمان", "خصم"]),
            new("/More", "كل الإعدادات", "more", ["المزيد"]),
        ]),
    ];

    public static readonly Group[] EmployeeGroups =
    [
        new("inventory", "المخزون", "box", [
            new("/Inventory", "أرصدة المخزون", "box", ["مخزن", "رصيد"]),
            new("/StockAlerts", "نواقص المخزون", "alert", ["حد الطلب"]),
        ]),
    ];

    /// <summary>Quick-create entries for the header "+ جديد" menu (Admin/Owner only).</summary>
    public static readonly Link[] QuickCreate =
    [
        new("/Sales/Create", "فاتورة بيع", "out", ["صادر"]),
        new("/Purchases/Create", "فاتورة شراء", "in", ["وارد"]),
        new("/Payments/Pay", "سند قبض / صرف", "money", ["تحصيل", "سداد"]),
        new("/Expenses/Create", "مصروف", "wallet"),
        new("/Production/Create", "أمر تشغيل", "factory", ["إنتاج"]),
        new("/Sorting/Create", "عملية فرز", "filter"),
        new("/Treasury/Transfer", "تحويل بين الخزائن", "arrow"),
        new("/Customers/Edit", "عميل جديد", "users"),
        new("/Items/Edit", "صنف جديد", "box"),
    ];

    /// <summary>Lists the palette can search by keyword through each screen's existing <c>q</c> filter.</summary>
    public static readonly (string Href, string Label)[] SearchTargets =
    [
        ("/Customers", "العملاء"), ("/Suppliers", "الموردين"), ("/Items", "الأصناف"),
        ("/Sales", "فواتير البيع"), ("/Purchases", "فواتير الشراء"), ("/Inventory", "المخزون"),
        ("/Workers", "العمال"),
    ];

    public static Group[] For(bool finance) => finance ? FinanceGroups : EmployeeGroups;

    /// <summary>The link whose path is the longest prefix of the current path wins.</summary>
    public static Link? Active(Group[] groups, string path)
    {
        path = path.TrimEnd('/');
        if (path.EndsWith("/Index", StringComparison.OrdinalIgnoreCase)) path = path[..^6];
        Link? best = null;
        foreach (var link in groups.SelectMany(g => g.Links))
        {
            var href = link.Href.TrimEnd('/');
            var match = path.Equals(href, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(href + "/", StringComparison.OrdinalIgnoreCase);
            if (match && (best == null || href.Length > best.Href.Length)) best = link;
        }
        return best;
    }

    public static Group? GroupOf(Group[] groups, Link? link) => link == null ? null : groups.FirstOrDefault(g => g.Links.Contains(link));
}
