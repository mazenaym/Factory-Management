using Microsoft.AspNetCore.Mvc;

namespace PlasticFactoryManagement.Helpers;

/// <summary>
/// TASK-061: the single navigation source. The flat sidebar, every module hub page, the in-module tabs,
/// the breadcrumb, the Ctrl+K palette, the "+ جديد" menu, the mobile bottom navigation and the URL
/// scheme itself (<see cref="Mounts"/> → conventional routes in Program.cs) are all read from here.
/// Presentation only: it maps existing controller actions to new URLs and never adds endpoints.
/// </summary>
public static class NavigationConfig
{
    /// <summary>Policy name meaning "Admin or Owner" (see Program.cs). Null means any signed-in user.</summary>
    public const string Finance = "Finance";

    public sealed record NavChild(string Label, string Route, string Icon, string Description, string? BadgeSource = null, string? Permission = Finance, string[]? Keywords = null)
    {
        /// <summary>The route without its query string: what the current page is matched against.</summary>
        public string Path => Route.Split('?')[0];
    }

    public sealed record NavAction(string Label, string Route, string Icon);

    public sealed record NavModule(string Key, string Label, string Icon, string Description, NavAction? Primary, NavChild[] Children, string? LegacyIndex = null)
    {
        /// <summary>The module hub, e.g. <c>/sales</c>.</summary>
        public string Route => "/" + Key;
    }

    /// <summary>
    /// Maps an existing controller (or one of its actions) under a module URL. <paramref name="Action"/> null mounts the
    /// whole controller as <c>{Template}/{action=Index}/{id?}</c>; otherwise <paramref name="Template"/> is the exact URL of
    /// that action. Order matters for link generation: single-action mounts come before their controller's catch-all.
    /// </summary>
    public sealed record Mount(string Template, string Controller, string? Action = null);

    public static readonly NavModule[] Modules =
    [
        new("production", "الإنتاج", "factory", "تشغيل الكميات: فرز الخامات، أوامر التشغيل ومراحل الإنتاج.",
            new("أمر تشغيل", "/production/orders/Create", "plus"), [
            new("لوحة التشغيل", "/production/workbench", "factory", "الكميات الجاهزة للتشغيل وما يحتاج تحويل.", Keywords: ["تشغيل", "دفعات"]),
            new("سجل الفرز", "/production/sorting", "filter", "عمليات فرز الخامات ونواتجها والهالك.", Keywords: ["فرز"]),
            new("أوامر التشغيل", "/production/orders", "factory", "كسارة وخرازة وكل أوامر الإنتاج وتكلفتها.", Keywords: ["انتاج", "إنتاج", "كسارة", "خرازة"]),
            new("مراحل الإنتاج", "/production/stages", "settings", "تعريف مراحل الإنتاج وترتيبها.", Keywords: ["مراحل"]),
        ]),
        new("inventory", "المخزون", "box", "أرصدة المواد، النواقص، الجرد والتسويات.",
            new("تسوية مخزون", "/inventory/adjustments/Create", "plus"), [
            new("أرصدة المخزون", "/inventory/balances", "box", "الرصيد الحالي لكل مادة ودفعاتها.", Permission: null, Keywords: ["مخزن", "رصيد", "دفعة"]),
            new("نواقص المخزون", "/inventory/alerts", "alert", "المواد عند حد الطلب أو أقل.", BadgeSource: "lowStock", Permission: null, Keywords: ["حد الطلب", "نواقص", "حد أدنى"]),
            new("جرد المخزون", "/inventory/counts", "check", "جلسات الجرد الفعلي ومقارنتها بالدفتر.", Keywords: ["جرد"]),
            new("تسويات المخزون", "/inventory/adjustments", "scale", "تسويات الزيادة والعجز والهالك.", Keywords: ["تسوية", "هالك"]),
            new("الأصناف", "/inventory/items", "box", "تعريف المواد والخامات ووحداتها.", Keywords: ["مواد", "صنف", "خامات"]),
            new("رصيد افتتاحي", "/inventory/opening", "box", "إدخال أرصدة المخزون الافتتاحية.", Keywords: ["افتتاحي"]),
        ], LegacyIndex: "/inventory/balances"),
        new("sales", "المبيعات", "out", "فواتير البيع، الأوامر، العروض، المرتجعات والعملاء.",
            new("فاتورة بيع", "/sales/invoices/Create", "plus"), [
            new("فواتير البيع", "/sales/invoices", "out", "كل فواتير الصادر وتحصيلها.", Keywords: ["صادر", "بيع", "فاتورة"]),
            new("أوامر البيع", "/sales/orders", "out", "طلبيات العملاء وتسليمها.", BadgeSource: "lateDeliveries", Keywords: ["طلبيات", "أمر بيع"]),
            new("عروض الأسعار", "/sales/quotations", "out", "عروض الأسعار وتحويلها لأوامر.", BadgeSource: "expiringQuotations", Keywords: ["عرض سعر"]),
            new("مرتجعات البيع", "/sales/returns", "arrow", "مرتجعات العملاء وأثرها على المخزون.", Keywords: ["مرتجع"]),
            new("العملاء", "/sales/customers", "users", "بيانات العملاء وكشوف حساباتهم.", Keywords: ["عميل", "زبون"]),
            new("قوائم الأسعار", "/sales/price-lists", "money", "أسعار البيع لكل صنف وعميل.", Keywords: ["سعر", "أسعار"]),
        ], LegacyIndex: "/sales/invoices"),
        new("purchases", "المشتريات", "in", "فواتير الشراء، أوامر الشراء، المرتجعات والموردين.",
            new("فاتورة شراء", "/purchases/invoices/Create", "plus"), [
            new("فواتير الشراء", "/purchases/invoices", "in", "كل فواتير الوارد ومصاريفها.", Keywords: ["وارد", "شراء", "فاتورة"]),
            new("أوامر الشراء", "/purchases/orders", "in", "أوامر الشراء المفتوحة واستلامها.", BadgeSource: "openPurchaseOrders", Keywords: ["أمر شراء"]),
            new("مرتجعات الشراء", "/purchases/returns", "arrow", "المرتجعات للموردين.", Keywords: ["مرتجع"]),
            new("الموردين", "/purchases/suppliers", "users", "بيانات الموردين وكشوف حساباتهم.", Keywords: ["مورد"]),
        ], LegacyIndex: "/purchases/invoices"),
        new("treasury", "الخزينة", "wallet", "الخزائن والبنوك، السندات، التحويلات والشيكات.",
            new("سند قبض / صرف", "/treasury/payments/Pay", "plus"), [
            new("الخزائن والبنوك", "/treasury/accounts", "wallet", "أرصدة كل خزينة وبنك ومحفظة.", Keywords: ["خزنة", "بنك", "رصيد", "محفظة"]),
            new("ملخص اليوم", "/treasury/daily", "calendar", "المقبوض والمدفوع اليوم.", Keywords: ["يومية"]),
            new("حركة الخزينة", "/treasury/movements", "trend", "كل الحركات النقدية بالفلاتر.", Keywords: ["حركة"]),
            new("سند قبض / صرف", "/treasury/payments/Pay", "money", "تحصيل من عميل أو سداد لمورد.", Keywords: ["تحصيل", "سداد", "دفع", "قبض"]),
            new("تحويل بين الحسابات", "/treasury/transfer", "arrow", "نقل رصيد بين خزينة وبنك.", Keywords: ["تحويل"]),
            new("الشيكات", "/treasury/cheques", "money", "الشيكات الواردة والصادرة ومواعيدها.", Keywords: ["شيك"]),
            new("التسوية البنكية", "/treasury/reconciliations", "check", "مطابقة كشف البنك مع الدفتر.", Keywords: ["تسوية"]),
        ], LegacyIndex: "/treasury/accounts"),
        new("accounts", "الحسابات", "chart", "أرصدة الأطراف، المصروفات، أعمار الديون والمحاسبة العامة.",
            new("مصروف", "/accounts/expenses/Create", "plus"), [
            new("أرصدة العملاء والموردين", "/accounts/balances", "users", "المديونيات الحالية لكل طرف.", Keywords: ["كشف حساب", "مديونية"]),
            new("المصروفات", "/accounts/expenses", "money", "تسجيل المصروفات وتصنيفها.", Keywords: ["مصروف"]),
            new("أعمار الديون", "/accounts/aging", "calendar", "المتأخرات حسب مدة الاستحقاق.", Keywords: ["متأخرات", "آجل"]),
            new("المحاسبة العامة", "/accounts/general", "chart", "دليل الحسابات وأرصدة الأستاذ.", Keywords: ["قيود", "دليل الحسابات"]),
            new("دفتر اليومية", "/accounts/journal", "chart", "القيود اليومية والقيود اليدوية.", Keywords: ["قيد"]),
            new("الجمعيات", "/accounts/associations", "users", "الجمعيات وأقساطها.", Keywords: ["جمعية"]),
            new("السنوات المالية", "/accounts/fiscal", "calendar", "فتح وإقفال الفترات المالية.", Keywords: ["إقفال", "فترة"]),
        ], LegacyIndex: "/accounts/balances"),
        new("workers", "العمال", "users", "بيانات العمال، الحضور، الأجور والسلف.",
            new("حضور اليوم", "/workers/attendance/Day", "check"), [
            new("العمال", "/workers/staff", "users", "بيانات العمال ويومياتهم.", Keywords: ["عامل", "موظف"]),
            new("حضور اليوم", "/workers/attendance/Day", "check", "تسجيل الحضور والغياب لليوم.", Keywords: ["حضور", "غياب"]),
            new("الأجور", "/workers/payroll", "money", "كشوف الأجور الأسبوعية.", Keywords: ["مرتبات", "رواتب"]),
            new("السلف", "/workers/advances", "money", "سلف العمال وخصمها.", Keywords: ["سلفة"]),
        ], LegacyIndex: "/workers/staff"),
        new("reports", "التقارير", "chart", "التقارير التشغيلية والربحية والقوائم المالية.",
            null, [
            new("التقارير التشغيلية", "/reports/operations", "chart", "المخزون والمبيعات والمشتريات بالفترة.", Keywords: ["تقرير"]),
            new("الربحية", "/reports/profitability", "trend", "ربح كل صنف وعميل وفاتورة.", Keywords: ["ربح", "أرباح"]),
            new("ميزان المراجعة", "/reports/financial/TrialBalance", "scale", "أرصدة الحسابات مدين ودائن.", Keywords: ["ميزان"]),
            new("قائمة الدخل", "/reports/financial/IncomeStatement", "trend", "الإيرادات والمصروفات وصافي الربح.", Keywords: ["أرباح وخسائر"]),
            new("الميزانية العمومية", "/reports/financial/BalanceSheet", "chart", "المركز المالي في تاريخ.", Keywords: ["مركز مالي"]),
        ], LegacyIndex: "/reports/operations"),
        new("settings", "الإعدادات", "settings", "بيانات الشركة، ربط الحسابات، التصنيفات وشروط البيع.",
            null, [
            new("بيانات الشركة والطباعة", "/settings/company", "settings", "الاسم والشعار وإعدادات الطباعة.", Keywords: ["شعار", "لوجو", "طباعة"]),
            new("إعدادات المحاسبة", "/settings/accounting", "settings", "ربط العمليات بالحسابات.", Keywords: ["ربط الحسابات"]),
            new("تصنيفات المصروفات", "/settings/expense-categories", "settings", "تصنيفات المصروفات وربطها.", Keywords: ["تصنيف"]),
            new("شروط البيع والائتمان", "/settings/commercial-terms", "settings", "حدود الائتمان والخصومات وشروط السداد.", Keywords: ["حد ائتمان", "خصم"]),
            new("كل الإعدادات", "/settings/all", "more", "باقي الإعدادات والأدوات.", Keywords: ["المزيد"]),
        ]),
    ];

    /// <summary>Every module controller and the URL it now lives under. The old <c>/{controller}/{action}</c> URLs redirect here.</summary>
    public static readonly Mount[] Mounts =
    [
        new("production/workbench", "Operations"),
        new("production/sorting", "Sorting"),
        new("production/orders", "Production"),
        new("production/stages", "ProductionStages"),

        new("inventory/opening", "Inventory", "Opening"),
        new("inventory/opening/details/{id}", "Inventory", "OpeningDetails"),
        new("inventory/balances", "Inventory"),
        new("inventory/alerts", "StockAlerts"),
        new("inventory/counts", "StockCounts"),
        new("inventory/adjustments", "InventoryAdjustments"),
        new("inventory/items", "Items"),

        new("sales/invoices", "Sales"),
        new("sales/orders", "SalesOrders"),
        new("sales/quotations", "Quotations"),
        new("sales/returns", "SalesReturns"),
        new("sales/customers", "Customers"),
        new("sales/price-lists", "PriceLists"),

        new("purchases/invoices", "Purchases"),
        new("purchases/orders", "PurchaseOrders"),
        new("purchases/returns", "PurchaseReturns"),
        new("purchases/suppliers", "Suppliers"),

        new("treasury/daily", "Treasury", "Daily"),
        new("treasury/movements", "Treasury", "Movements"),
        new("treasury/transfer", "Treasury", "Transfer"),
        new("treasury/accounts", "Treasury"),
        new("treasury/payments", "Payments"),
        new("treasury/cheques", "Cheques"),
        new("treasury/reconciliations", "Reconciliations"),

        new("accounts/aging", "CommercialTerms", "Aging"),
        new("accounts/aging/party/{id}", "CommercialTerms", "AgingParty"),
        new("accounts/journal", "Accounting", "Journal"),
        new("settings/accounting", "Accounting", "Settings"),
        new("accounts/balances", "Accounts"),
        new("accounts/expenses", "Expenses"),
        new("accounts/general", "Accounting"),
        new("accounts/associations", "Associations"),
        new("accounts/fiscal", "Fiscal"),

        new("workers/staff", "Workers"),
        new("workers/attendance", "Attendance"),
        new("workers/payroll", "Payroll"),
        new("workers/advances", "WorkerAdvances"),

        new("reports/profitability", "Reports", "Profitability"),
        new("reports/operations", "Reports"),
        new("reports/financial", "FinancialReports"),

        new("settings/company", "CompanySettings"),
        new("settings/expense-categories", "ExpenseCategories"),
        new("settings/commercial-terms", "CommercialTerms"),
        new("settings/all", "More"),
    ];

    /// <summary>Mobile bottom navigation: the four most used destinations ("home" = dashboard). The rest go in "المزيد".</summary>
    public static readonly string[] BottomNav = ["home", "sales", "treasury", "inventory"];

    /// <summary>Quick-create entries for "+ جديد" (header menu on desktop, floating button on mobile). Admin/Owner only.</summary>
    public static readonly NavChild[] QuickCreate =
    [
        new("فاتورة بيع", "/sales/invoices/Create", "out", "", Keywords: ["صادر"]),
        new("فاتورة شراء", "/purchases/invoices/Create", "in", "", Keywords: ["وارد"]),
        new("سند قبض / صرف", "/treasury/payments/Pay", "money", "", Keywords: ["تحصيل", "سداد"]),
        new("مصروف", "/accounts/expenses/Create", "wallet", ""),
        new("أمر تشغيل", "/production/orders/Create", "factory", "", Keywords: ["إنتاج"]),
        new("عملية فرز", "/production/sorting/Create", "filter", ""),
        new("تحويل بين الخزائن", "/treasury/transfer", "arrow", ""),
        new("عميل جديد", "/sales/customers/Edit", "users", ""),
        new("صنف جديد", "/inventory/items/Edit", "box", ""),
    ];

    /// <summary>Lists the palette can search by keyword through each screen's existing <c>q</c> filter.</summary>
    public static readonly (string Href, string Label, string? Permission)[] SearchTargets =
    [
        ("/sales/customers", "العملاء", Finance), ("/purchases/suppliers", "الموردين", Finance), ("/inventory/items", "الأصناف", Finance),
        ("/sales/invoices", "فواتير البيع", Finance), ("/purchases/invoices", "فواتير الشراء", Finance), ("/inventory/balances", "المخزون", null),
        ("/workers/staff", "العمال", Finance),
    ];

    public static bool Allowed(string? permission, bool finance) => permission == null || finance;

    public static NavChild[] VisibleChildren(NavModule module, bool finance) => module.Children.Where(c => Allowed(c.Permission, finance)).ToArray();

    /// <summary>Modules with at least one screen the user may open, each with only those screens.</summary>
    public static NavModule[] For(bool finance) => Modules
        .Select(m => m with { Children = VisibleChildren(m, finance), Primary = finance ? m.Primary : null })
        .Where(m => m.Children.Length > 0).ToArray();

    public static NavModule? Find(string? key) => Modules.FirstOrDefault(m => string.Equals(m.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Controllers that live under a module URL (used by the legacy-URL redirect).</summary>
    public static readonly HashSet<string> MountedControllers = new(Mounts.Select(m => m.Controller), StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string? path)
    {
        path = (path ?? "/").Split('?')[0].TrimEnd('/');
        if (path.EndsWith("/Index", StringComparison.OrdinalIgnoreCase)) path = path[..^6];
        return path.Length == 0 ? "/" : path;
    }

    private static bool Under(string path, string prefix) =>
        path.Equals(prefix, StringComparison.OrdinalIgnoreCase) || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);

    public sealed record Location(NavModule? Module, NavChild? Child, bool IsHub, bool IsHome, string Path = "/")
    {
        public static readonly Location None = new(null, null, false, false);
        /// <summary>True on the screen's own list page (not on a create/details page below it).</summary>
        public bool AtChildRoot => Child != null && Path.Equals(Normalize(Child.Path), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Finds the module (by URL prefix) and the screen (longest matching route) of a canonical path.</summary>
    public static Location Locate(NavModule[] visible, string path)
    {
        path = Normalize(path);
        if (path is "/" or "/Home") return new(null, null, false, true, path);
        var module = visible.FirstOrDefault(m => Under(path, m.Route));
        if (module == null) return new(null, null, false, false, path);
        var child = module.Children.Where(c => Under(path, Normalize(c.Path))).OrderByDescending(c => Normalize(c.Path).Length).FirstOrDefault();
        return new(module, child, path.Equals(module.Route, StringComparison.OrdinalIgnoreCase), false, path);
    }

    /// <summary>
    /// The current location, resolved once per request. A page re-rendered after a POST to an old URL is still placed
    /// correctly because the canonical URL is generated from the matched controller/action, not read from the address bar.
    /// </summary>
    public static Location Current(Microsoft.AspNetCore.Http.HttpContext context, IUrlHelper url, bool finance)
    {
        if (context.Items["nav.location"] is Location cached) return cached;
        var values = context.Request.RouteValues;
        var controller = values["controller"]?.ToString();
        var path = context.Request.Path.Value ?? "/";
        if (controller != null && MountedControllers.Contains(controller))
            path = url.Action(values["action"]?.ToString(), controller, new { id = values["id"] }) ?? path;
        var location = Locate(For(finance), path);
        context.Items["nav.location"] = location;
        return location;
    }
}
