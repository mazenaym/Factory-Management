using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-058: turns each screen's own read service into an ExportTable with ALL matching rows (never only the current page),
// capped at ExportService.Cap + a flag. Filters are the screen's filters (same names, same defaults); nothing here re-implements a screen query
// except the plain lists that had no read service (items, workers, payments, batches, party statement).
public class ExportQueryService(ApplicationDbContext db, ReportService reports, ProfitabilityReportService profitability, DocumentReadService documents, FinancialReportService financial,
    AccountingService accounting, TreasuryService treasury, AgingService aging, StockCountService counts, InventoryAdjustmentService adjustments, StockAlertService alerts,
    ReturnReadService returns, OrderReadService orders, TreasuryReportService treasuryReports)
{
    private const int Fetch = ExportService.Cap + 1;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static ExportTable Cap(ExportTable t)
    {
        t.MatchedRows = t.Rows.Count;
        if (t.Rows.Count > ExportService.Cap) { t.Truncated = true; t.Rows = t.Rows.Take(ExportService.Cap).ToList(); }
        return t;
    }
    private static void F(ExportTable t, string label, object? value)
    {
        var text = value switch { null => null, DateOnly d => PrintableDocumentService.Day(d), string s => string.IsNullOrWhiteSpace(s) ? null : s, _ => value.ToString() };
        if (text != null) t.Filters.Add((label, text));
    }
    private static ExportColumn Text(string h) => new(h);
    private static ExportColumn Date(string h) => new(h, ExportKind.Date);
    private static ExportColumn Money(string h, bool finance = true, bool total = true) => new(h, ExportKind.Money, finance, total);
    private static ExportColumn Kg(string h, bool total = true) => new(h, ExportKind.Kg, false, total);
    private static ExportColumn Cost(string h) => new(h, ExportKind.UnitCost, true);

    // Pages through a service whose screen paginates at 50, until the cap is exceeded.
    private static async Task<List<T>> All<T>(Func<int, Task<(List<T> Rows, bool HasNext)>> page)
    {
        var all = new List<T>();
        for (var p = 1; p <= Fetch / 50 + 2; p++)
        {
            var (rows, next) = await page(p);
            all.AddRange(rows);
            if (!next || all.Count > ExportService.Cap) break;
        }
        return all;
    }

    // ---------- generic screens built on ReportService (inventory, sales, purchases, sorting, production, expenses, cheques, balances, payroll, attendance, advances, associations, prices) ----------
    public async Task<ExportTable> Report(string type, DateOnly? from, DateOnly? to, string? q, int? itemId, int? partyId, int? workerId, int? categoryId, string? status)
    {
        var r = await reports.Get(type, from, to, 1, q, itemId, partyId, workerId, categoryId, status, Fetch);
        var t = new ExportTable { Sheet = r.Title, Title = r.Title };
        F(t, "من", from); F(t, "إلى", to); F(t, "بحث", q); F(t, "الحالة", status);
        if (itemId.HasValue) F(t, "المادة", await db.Items.Where(x => x.Id == itemId).Select(x => x.Name).FirstOrDefaultAsync());
        if (partyId.HasValue) F(t, "الطرف", await db.Parties.Where(x => x.Id == partyId).Select(x => x.Name).FirstOrDefaultAsync());
        if (workerId.HasValue) F(t, "العامل", await db.Set<Worker>().Where(x => x.Id == workerId).Select(x => x.Name).FirstOrDefaultAsync());
        if (categoryId.HasValue) F(t, "فئة المصروف", await db.Set<ExpenseCategory>().Where(x => x.Id == categoryId).Select(x => x.Name).FirstOrDefaultAsync());
        var rows = r.Rows;
        if (type == "Waste" && rows.Count > 0) // last row is the revenue summary line, not a document row
        {
            t.Notes.Add(rows[^1][0] + ": " + rows[^1][1]);
            rows = rows[..^1];
        }
        t.Notes.AddRange(r.Notices);
        FromStrings(t, r.Columns, rows);
        t.ShowTotals = type is not ("Prices" or "Attendance");
        return Cap(t);
    }

    public async Task<ExportTable> Profitability(ProfitabilityFilter filter)
    {
        filter.Page = 1;
        filter.PageSize = Fetch;
        var r = await profitability.Get(filter);
        var t = new ExportTable { Sheet = "الربحية", Title = r.Title.Length > 0 ? r.Title : "تقارير الربحية" };
        F(t, "القسم", filter.Section); F(t, "من", filter.From); F(t, "إلى", filter.To); F(t, "المرحلة", filter.Stage == null ? null : Labels.Name(filter.Stage));
        if (filter.ItemId.HasValue) F(t, "المادة", await db.Items.Where(x => x.Id == filter.ItemId).Select(x => x.Name).FirstOrDefaultAsync());
        if (filter.SupplierId.HasValue) F(t, "المورد", await db.Parties.Where(x => x.Id == filter.SupplierId).Select(x => x.Name).FirstOrDefaultAsync());
        if (filter.CustomerId.HasValue) F(t, "العميل", await db.Parties.Where(x => x.Id == filter.CustomerId).Select(x => x.Name).FirstOrDefaultAsync());
        if (filter.BatchId.HasValue) F(t, "الدفعة", filter.BatchId);
        t.Notes.AddRange(r.Notices);
        foreach (var m in r.Totals) t.Notes.Add("الإجمالي — " + m.Label + ": " + (m.Value?.ToString("#,##0.00####", Inv) ?? "—"));
        FromStrings(t, r.Columns, r.Rows);
        t.ShowTotals = false; // profitability rows mix per-unit and absolute columns; the report's own totals are listed above the table
        t.MatchedRows = r.RowCount;
        t.Truncated = r.RowCount > ExportService.Cap;
        return t;
    }

    // ---------- lists ----------
    public async Task<ExportTable> Documents(DocumentKind kind, DateOnly? from, DateOnly? to, string? q)
    {
        var list = await documents.List(kind, from, to, q, 1, Fetch);
        var transform = kind is DocumentKind.Sorting or DocumentKind.Production;
        var t = new ExportTable { Sheet = Labels.Name(kind), Title = Labels.Name(kind) };
        F(t, "من", from); F(t, "إلى", to); F(t, "بحث", q);
        t.Columns = transform
            ? [Text("المستند"), Date("التاريخ"), Text("المرحلة / الطرف"), Text("الحالة"), Kg("مدخلات كجم"), Kg("مخرجات كجم"), Kg("هالك كجم"), Money("إجمالي القيمة ج.م"), Money("تكلفة تشغيل ج.م")]
            : [Text("المستند"), Date("التاريخ"), Text(kind == DocumentKind.Sale ? "العميل" : "المورد"), Text("الحالة"), Money("الإجمالي ج.م")];
        foreach (var d in list)
        {
            var status = d.Status == DocumentStatus.Cancelled ? "ملغى" : "معتمد";
            t.Rows.Add(transform
                ? [d.Number, d.Date, d.Party?.Name ?? d.ProductionStage?.Name, status, d.InputKg, d.OutputKg, d.WasteKg, d.Total, d.DirectCost]
                : [d.Number, d.Date, d.Party?.Name, status, d.Total]);
        }
        return Cap(t);
    }

    public async Task<ExportTable> Inventory(int? itemId, string? q)
    {
        var query = MaterialStockQuery.Balances(db);
        if (itemId.HasValue) query = query.Where(x => x.ItemId == itemId);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Code.Contains(q) || x.Name.Contains(q));
        var t = new ExportTable { Sheet = "المخزون", Title = "أرصدة المخزون", Columns = [Text("الكود"), Text("المادة"), Text("المرحلة"), Kg("الرصيد كجم"), Money("قيمة المخزون ج.م"), Cost("متوسط التكلفة / كجم")] };
        F(t, "بحث", q);
        if (itemId.HasValue) F(t, "المادة", await db.Items.Where(x => x.Id == itemId).Select(x => x.Name).FirstOrDefaultAsync());
        foreach (var s in await query.OrderBy(x => x.Name).ThenBy(x => x.ItemId).Take(Fetch).ToListAsync())
            t.Rows.Add([s.Code, s.Name, Labels.Name(s.Stage), s.Quantity, s.Cost, s.Quantity == 0 ? 0m : s.Cost / s.Quantity]);
        return Cap(t);
    }

    public async Task<ExportTable> Batches(int? itemId, string? q, bool onlyAvailable)
    {
        var query = db.Batches.AsNoTracking().Include(x => x.Item).AsQueryable();
        if (itemId.HasValue) query = query.Where(x => x.ItemId == itemId);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Number.Contains(q) || x.Item.Name.Contains(q));
        if (onlyAvailable) query = query.Where(x => x.AvailableKg > 0);
        var t = new ExportTable { Sheet = "الدفعات", Title = "دفعات المخزون", Columns = [Text("رقم الدفعة"), Text("المادة"), Date("التاريخ"), Kg("الكمية الأصلية كجم"), Kg("المتاح كجم"), Money("التكلفة الأصلية ج.م"), Money("التكلفة المتبقية ج.م"), Cost("تكلفة الكجم المتاح")] };
        F(t, "بحث", q); F(t, "المتاح فقط", onlyAvailable ? "نعم" : null);
        if (itemId.HasValue) F(t, "المادة", await db.Items.Where(x => x.Id == itemId).Select(x => x.Name).FirstOrDefaultAsync());
        foreach (var b in await query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).Take(Fetch).ToListAsync())
            t.Rows.Add([b.Number, b.Item.Name, b.Date, b.OriginalKg, b.AvailableKg, b.OriginalCost, b.RemainingCost, b.AvailableKg == 0 ? 0m : b.RemainingCost / b.AvailableKg]);
        return Cap(t);
    }

    public async Task<ExportTable> Payments(int? partyId, DateOnly? from, DateOnly? to)
    {
        var query = db.Set<PartyPayment>().AsNoTracking().Include(x => x.Party).Include(x => x.CashAccount).Include(x => x.Document).AsQueryable();
        if (partyId.HasValue) query = query.Where(x => x.PartyId == partyId);
        if (from.HasValue) query = query.Where(x => x.Date >= from);
        if (to.HasValue) query = query.Where(x => x.Date <= to);
        var t = new ExportTable
        {
            Sheet = "المدفوعات", Title = "المدفوعات والمقبوضات",
            Columns = [Date("التاريخ"), Text("الطرف"), Text("النوع"), Money("المبلغ ج.م"), Text("طريقة السداد"), Text("الخزنة / البنك"), Text("المرجع"), Text("المستند"), Text("الحالة")]
        };
        F(t, "من", from); F(t, "إلى", to);
        if (partyId.HasValue) F(t, "الطرف", await db.Parties.Where(x => x.Id == partyId).Select(x => x.Name).FirstOrDefaultAsync());
        foreach (var p in await query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).Take(Fetch).ToListAsync())
            t.Rows.Add([p.Date, p.Party.Name, p.Party.Kind == PartyKind.Customer ? "قبض" : "صرف", p.Cancelled ? 0m : p.Amount, Labels.Name(p.Method), p.CashAccount?.Name, p.Reference, p.Document?.Number, p.Cancelled ? "ملغى" : "ساري"]);
        return Cap(t);
    }

    public async Task<ExportTable> Statement(int partyId, DateOnly? from, DateOnly? to)
    {
        var party = await db.Parties.AsNoTracking().SingleOrDefaultAsync(x => x.Id == partyId) ?? throw new BusinessException("الطرف غير موجود");
        var supplier = party.Kind == PartyKind.Supplier;
        var start = from ?? DateOnly.MinValue;
        var end = to ?? DateOnly.MaxValue;
        var opening = from.HasValue ? await db.Set<LedgerEntry>().AsNoTracking().Where(x => x.PartyId == partyId && x.Date < start).SumAsync(x => (decimal?)x.Amount) ?? 0 : 0;
        var t = new ExportTable
        {
            Sheet = "كشف حساب", Title = (supplier ? "كشف حساب المورد: " : "كشف حساب العميل: ") + party.Name, ShowTotals = true,
            Columns = [Date("التاريخ"), Text("المستند"), Text("البيان"), Money(supplier ? "مشتريات ج.م" : "مدين ج.م"), Money(supplier ? "مدفوع / تسوية ج.م" : "دائن ج.م"), Money("الرصيد ج.م", total: false)]
        };
        F(t, "من", from); F(t, "إلى", to);
        var balance = opening;
        if (from.HasValue) t.Rows.Add([null, null, "رصيد سابق", null, null, balance]);
        foreach (var e in await db.Set<LedgerEntry>().AsNoTracking().Include(x => x.Document).Where(x => x.PartyId == partyId && x.Date >= start && x.Date <= end).OrderBy(x => x.Date).ThenBy(x => x.Id).Take(Fetch).ToListAsync())
        {
            balance += e.Amount;
            t.Rows.Add([e.Date, e.Document?.Number, e.Description, e.Amount >= 0 ? e.Amount : null, e.Amount < 0 ? -e.Amount : null, balance]);
        }
        return Cap(t);
    }

    public async Task<ExportTable> Items(string? q)
    {
        var t = new ExportTable { Sheet = "المواد", Title = "المواد", ShowTotals = false, Columns = [Text("الكود"), Text("المادة"), Text("التصنيف"), Text("المرحلة"), Text("الحالة"), Text("ملاحظات")] };
        F(t, "بحث", q);
        foreach (var i in await db.Set<Item>().AsNoTracking().Where(x => q == null || x.Name.Contains(q)).OrderBy(x => x.Name).Take(Fetch).ToListAsync())
            t.Rows.Add([i.Code, i.Name, i.Category, Labels.Name(i.Stage), i.IsActive ? "نشط" : "مؤرشف", i.Notes]);
        return Cap(t);
    }

    public async Task<ExportTable> Workers(string? q)
    {
        var t = new ExportTable { Sheet = "العمال", Title = "العمال", ShowTotals = false, Columns = [Text("العامل"), Text("الهاتف"), Text("الحالة")] };
        F(t, "بحث", q);
        foreach (var w in await db.Set<Worker>().AsNoTracking().Where(x => q == null || x.Name.Contains(q)).OrderByDescending(x => x.IsActive).ThenBy(x => x.Name).Take(Fetch).ToListAsync())
            t.Rows.Add([w.Name, w.Phone, w.IsActive ? "نشط" : "غير نشط"]);
        return Cap(t);
    }

    // ---------- TASK-050..057 screens ----------
    public async Task<ExportTable> TreasuryStatement(int accountId, DateOnly? from, DateOnly? to)
    {
        var s = await treasury.Statement(accountId, from, to) ?? throw new BusinessException("الحساب غير موجود");
        var t = new ExportTable { Sheet = "كشف حساب خزنة", Title = "كشف حساب: " + s.Account.Name, Columns = [Date("التاريخ"), Text("النوع"), Text("البيان"), Money("وارد ج.م"), Money("صادر ج.م"), Money("الرصيد ج.م", total: false)] };
        F(t, "من", s.From); F(t, "إلى", s.To);
        t.Notes.Add("الرصيد الافتتاحي: " + s.OpeningBalance.ToString("#,##0.00", Inv) + " — الرصيد الختامي: " + s.ClosingBalance.ToString("#,##0.00", Inv));
        foreach (var r in s.Rows) t.Rows.Add([r.Date, Labels.Name(r.Kind), r.Description, r.In, r.Out, r.Balance]);
        return Cap(t);
    }

    public async Task<ExportTable> TreasuryDaily(DateOnly? date)
    {
        var d = await treasury.Daily(date ?? BusinessClock.Today);
        var t = new ExportTable { Sheet = "يومية الخزنة", Title = "يومية الخزنة", Columns = [Text("البند"), Money("وارد ج.م"), Money("صادر ج.م"), new ExportColumn("عدد الحركات", ExportKind.Integer, false, true)] };
        F(t, "اليوم", d.Date);
        foreach (var k in d.Kinds) t.Rows.Add([Labels.Name(k.Kind), k.In, k.Out, k.Count]);
        t.Notes.Add("حسب الحساب: " + string.Join(" | ", d.Accounts.Select(a => a.Account + " (وارد " + a.In.ToString("#,##0.00", Inv) + " / صادر " + a.Out.ToString("#,##0.00", Inv) + ")")));
        return Cap(t);
    }

    // TASK-059: the central movements screen with its filters; ALL matching rows (not the page), totals over the same rows.
    public async Task<ExportTable> TreasuryMovements(MovementFilter f)
    {
        var m = await treasuryReports.Movements(f, allRows: true);
        var t = new ExportTable { Sheet = "حركة الخزينة", Title = "حركة الخزينة", Columns = [Date("التاريخ"), Text("الحساب"), Text("نوع الحساب"), Text("الطريقة"), Text("النوع"), Text("البيان"), Text("الطرف"), Money("وارد ج.م"), Money("منصرف ج.م")] };
        F(t, "من", f.From); F(t, "إلى", f.To); F(t, "بحث", f.Q);
        if (f.AccountId.HasValue) F(t, "الحساب", m.Accounts.FirstOrDefault(x => x.Id == f.AccountId)?.Name);
        if (f.Type.HasValue) F(t, "نوع الحساب", Labels.Treasury(f.Type.Value));
        if (f.Method.HasValue) F(t, "طريقة الدفع", Labels.Method(f.Method.Value));
        if (f.Direction is "in" or "out") F(t, "الاتجاه", f.Direction == "in" ? "وارد" : "منصرف");
        if (f.Kind.HasValue) F(t, "نوع الحركة", Labels.Treasury(f.Kind.Value));
        if (f.PartyId.HasValue) F(t, "الطرف", m.Parties.FirstOrDefault(x => x.Id == f.PartyId)?.Name);
        F(t, "أقل مبلغ", f.MinAmount); F(t, "أعلى مبلغ", f.MaxAmount);
        t.Notes.Add("إجمالي الوارد: " + m.TotalIn.ToString("#,##0.00", Inv) + " — إجمالي المنصرف: " + m.TotalOut.ToString("#,##0.00", Inv) + " — الصافي: " + m.Net.ToString("#,##0.00", Inv) + " (كل الصفوف المطابقة)");
        foreach (var r in m.Rows) t.Rows.Add([r.Date, r.Account, Labels.Treasury(r.AccountType), Labels.Method(r.Method), Labels.Treasury(r.Kind), r.Description, r.Party, r.In, r.Out]);
        return Cap(t);
    }

    public async Task<ExportTable> Journal(JournalFilter f)
    {
        var t = new ExportTable { Sheet = "القيود", Title = "قيود اليومية", Columns = [Text("رقم القيد"), Date("التاريخ"), Text("البيان"), Text("المصدر"), Text("الحالة"), Money("الإجمالي ج.م")] };
        F(t, "من", f.From); F(t, "إلى", f.To); F(t, "المصدر", f.Source == null ? null : Labels.Journal(f.Source.Value)); F(t, "رقم القيد", f.Number);
        if (f.AccountId.HasValue) F(t, "الحساب", await db.Set<Account>().Where(x => x.Id == f.AccountId).Select(x => x.Code + " " + x.NameAr).FirstOrDefaultAsync());
        if (f.PartyId.HasValue) F(t, "الطرف", await db.Parties.Where(x => x.Id == f.PartyId).Select(x => x.Name).FirstOrDefaultAsync());
        var all = await All(async p =>
        {
            var m = await accounting.Journal(new JournalFilter { From = f.From, To = f.To, Source = f.Source, AccountId = f.AccountId, PartyId = f.PartyId, Number = f.Number, Page = p });
            return (m.Rows, m.Rows.Count == 50);
        });
        foreach (var r in all) t.Rows.Add([r.Number, r.Date, r.Description, Labels.Journal(r.SourceType), r.Status.ToString(), r.Total]);
        return Cap(t);
    }

    public async Task<ExportTable> AccountLedger(int? accountId, DateOnly? from, DateOnly? to)
    {
        var m = await accounting.Ledger(accountId, from, to);
        var t = new ExportTable { Sheet = "دفتر الأستاذ", Title = "دفتر الأستاذ" + (m.Account == null ? "" : ": " + m.Account.Code + " " + m.Account.NameAr), Columns = [Date("التاريخ"), Text("رقم القيد"), Text("البيان"), Text("الطرف"), Money("مدين ج.م"), Money("دائن ج.م"), Money("الرصيد ج.م", total: false)] };
        F(t, "من", m.From); F(t, "إلى", m.To);
        t.Notes.Add("الرصيد الافتتاحي: " + m.OpeningBalance.ToString("#,##0.00", Inv) + " — الرصيد الختامي: " + m.ClosingBalance.ToString("#,##0.00", Inv));
        foreach (var r in m.Rows) t.Rows.Add([r.Date, r.Number, r.Description, r.Party, r.Debit, r.Credit, r.Balance]);
        return Cap(t);
    }

    private static void Range(ExportTable t, StatementViewModel m) { F(t, "من", m.From); F(t, "إلى", m.To); }

    public async Task<ExportTable> TrialBalance(StatementFilter f, bool hideZero, bool leafOnly, bool excludeClosing)
    {
        var m = await financial.TrialBalance(f, hideZero, leafOnly, excludeClosing);
        var t = new ExportTable { Sheet = "ميزان المراجعة", Title = "ميزان المراجعة", Columns = [Text("الكود"), Text("الحساب"), Text("النوع"), Money("افتتاحي مدين ج.م"), Money("افتتاحي دائن ج.م"), Money("حركة مدينة ج.م"), Money("حركة دائنة ج.م"), Money("ختامي مدين ج.م"), Money("ختامي دائن ج.م")] };
        Range(t, m); F(t, "إخفاء الصفري", hideZero ? "نعم" : "لا"); F(t, "الحسابات الورقية فقط", leafOnly ? "نعم" : null); F(t, "استبعاد قيود الإقفال", excludeClosing ? "نعم" : null);
        foreach (var r in m.Rows)
            t.Rows.Add([r.Code, new string(' ', r.Depth * 2) + r.Name, Labels.Name(r.Type), r.OpeningDebit, r.OpeningCredit, r.MovementDebit, r.MovementCredit, r.ClosingDebit, r.ClosingCredit]);
        // the report's own totals count posting accounts once; summing parent + child rows would double them
        t.ShowTotals = false;
        t.Notes.Add($"إجمالي الميزان — افتتاحي: {m.OpeningDebit:#,##0.00} / {m.OpeningCredit:#,##0.00} | حركة: {m.MovementDebit:#,##0.00} / {m.MovementCredit:#,##0.00} | ختامي: {m.ClosingDebit:#,##0.00} / {m.ClosingCredit:#,##0.00}");
        return Cap(t);
    }

    public async Task<ExportTable> IncomeStatement(StatementFilter f, string? compare)
    {
        var m = await financial.IncomeStatement(f, compare);
        var t = new ExportTable { Sheet = "قائمة الدخل", Title = "قائمة الدخل", ShowTotals = false, Columns = [Text("القسم"), Text("الكود"), Text("الحساب"), Money("المبلغ ج.م", total: false)] };
        if (m.HasCompare) t.Columns.Add(Money("فترة المقارنة ج.م", total: false));
        Range(t, m);
        if (m.HasCompare) { F(t, "مقارنة من", m.CompareFrom); F(t, "مقارنة إلى", m.CompareTo); }
        void Section(StatementSection s)
        {
            foreach (var r in s.Rows) t.Rows.Add(m.HasCompare ? [s.Title, r.Code, r.Name, r.Amount, r.Compare ?? 0m] : [s.Title, r.Code, r.Name, r.Amount]);
            t.Rows.Add(m.HasCompare ? [s.Title, null, "إجمالي " + s.Title, s.Total, s.CompareTotal] : [s.Title, null, "إجمالي " + s.Title, s.Total]);
        }
        void Line(string label, decimal v, decimal c) => t.Rows.Add(m.HasCompare ? ["النتيجة", null, label, v, c] : ["النتيجة", null, label, v]);
        Section(m.Sales); Section(m.SalesDeductions); Line("صافي المبيعات", m.NetSales, m.CompareNetSales);
        Section(m.CostOfSales); Line("مجمل الربح", m.GrossProfit, m.CompareGrossProfit);
        Section(m.OtherRevenue); Section(m.Operating); Line("صافي الربح", m.NetProfit, m.CompareNetProfit);
        return Cap(t);
    }

    public async Task<ExportTable> BalanceSheet(DateOnly? asOf)
    {
        var m = await financial.BalanceSheet(asOf);
        var t = new ExportTable { Sheet = "الميزانية", Title = "الميزانية العمومية", ShowTotals = false, Columns = [Text("القسم"), Text("الكود"), Text("الحساب"), Money("الرصيد ج.م", total: false)] };
        F(t, "كما في", m.AsOf);
        void Part(string title, List<BalanceRow> rows, decimal total)
        {
            foreach (var r in rows) t.Rows.Add([title, r.Code, new string(' ', r.Depth * 2) + r.Name, r.Amount]);
            t.Rows.Add([title, null, "إجمالي " + title, total]);
        }
        Part("الأصول", m.Assets, m.TotalAssets); Part("الخصوم", m.Liabilities, m.TotalLiabilities); Part("حقوق الملكية", m.Equity, m.TotalEquity);
        t.Rows.Add(["حقوق الملكية", null, "أرباح الفترة الحالية غير المقفلة", m.CurrentProfit]);
        t.Rows.Add(["الفرق", null, "الأصول − (الخصوم + حقوق الملكية + الأرباح)", m.Difference]);
        return Cap(t);
    }

    public async Task<ExportTable> GeneralLedger(StatementFilter f, string? prefix)
    {
        var t = new ExportTable { Sheet = "الأستاذ العام", Title = "الأستاذ العام", ShowTotals = false, Columns = [Text("كود الحساب"), Text("الحساب"), Date("التاريخ"), Text("رقم القيد"), Text("البيان"), Text("الطرف"), Money("مدين ج.م"), Money("دائن ج.م"), Money("الرصيد ج.م", total: false)] };
        F(t, "بادئة الكود", prefix);
        for (var page = 1; t.Rows.Count <= ExportService.Cap; page++)
        {
            var m = await financial.GeneralLedger(f, prefix, page);
            if (page == 1) Range(t, m);
            if (m.Sections.Count == 0) break;
            foreach (var s in m.Sections)
            {
                t.Rows.Add([s.Code, s.Name, null, null, "رصيد افتتاحي", null, null, null, s.Opening]);
                foreach (var r in s.Rows) t.Rows.Add([s.Code, s.Name, r.Date, r.Number, r.Description, r.Party, r.Debit, r.Credit, r.Balance]);
                t.Rows.Add([s.Code, s.Name, null, null, "رصيد ختامي", null, null, null, s.Closing]);
            }
            if ((page - 1) * 50 + m.Sections.Count >= m.TotalAccounts) break;
        }
        return Cap(t);
    }

    public async Task<ExportTable> Aging(PartyKind kind, DateOnly? asOf)
    {
        var date = asOf ?? BusinessClock.Today;
        var rows = await aging.Report(kind, date);
        var t = new ExportTable
        {
            Sheet = "أعمار الديون", Title = kind == PartyKind.Customer ? "أعمار ديون العملاء" : "أعمار مستحقات الموردين",
            Columns = [Text("الطرف"), Money("الرصيد ج.م"), Money("غير مرتبط بمستند ج.م"), Money("رصيد دائن غير مطبق ج.م"), Money("جاري ج.م"), Money("1-30 يوماً ج.م"), Money("31-60 يوماً ج.م"), Money("61-90 يوماً ج.م"), Money("أكثر من 90 ج.م"), Money("إجمالي المتأخر ج.م")]
        };
        F(t, "كما في", date);
        foreach (var r in rows.OrderBy(x => x.Name)) t.Rows.Add([r.Name, r.Balance, r.Unlinked, r.UnappliedCredit, r.Buckets[0], r.Buckets[1], r.Buckets[2], r.Buckets[3], r.Buckets[4], r.Overdue]);
        return Cap(t);
    }

    public async Task<ExportTable> StockCounts(StockCountStatus? status)
    {
        var all = await All(async p => { var l = await counts.List(status, p); return (l, l.Count == 50); });
        var t = new ExportTable { Sheet = "الجرد", Title = "جلسات الجرد", Columns = [Text("الرقم"), Date("التاريخ"), Text("الحالة"), Text("النطاق"), new ExportColumn("البنود", ExportKind.Integer, false, true), new ExportColumn("المعدود", ExportKind.Integer, false, true), new ExportColumn("فروق", ExportKind.Integer, false, true)] };
        F(t, "الحالة", status == null ? null : Labels.Name(status));
        foreach (var r in all) t.Rows.Add([r.Number, r.Date, Labels.Name(r.Status), r.Scope, r.Lines, r.Counted, r.Differences]);
        return Cap(t);
    }

    public async Task<ExportTable> StockVariance(DateOnly? from, DateOnly? to, int? itemId)
    {
        var first = await counts.Variance(from, to, itemId, 1);
        var all = await All(async p => { var m = p == 1 ? first : await counts.Variance(from, to, itemId, p); return (m.Rows, m.HasNext); });
        var t = new ExportTable { Sheet = "فروق الجرد", Title = "تقرير فروق الجرد", Columns = [Text("الجرد"), Date("التاريخ"), Text("الدفعة"), Text("المادة"), Kg("النظام كجم", false), Kg("المعدود كجم", false), Kg("الفرق كجم"), Money("القيمة ج.م"), Text("السبب")] };
        F(t, "من", first.From); F(t, "إلى", first.To);
        if (itemId.HasValue) F(t, "المادة", await db.Items.Where(x => x.Id == itemId).Select(x => x.Name).FirstOrDefaultAsync());
        t.Notes.Add($"عجز: {first.LossKg:#,##0.000} كجم بقيمة {first.LossValue:#,##0.00} ج.م — زيادة: {first.GainKg:#,##0.000} كجم بقيمة {first.GainValue:#,##0.00} ج.م");
        foreach (var r in all) t.Rows.Add([r.CountNumber, r.Date, r.BatchNumber, r.ItemName, r.SystemKg, r.CountedKg, r.DifferenceKg, r.Value, r.Reason]);
        return Cap(t);
    }

    public async Task<ExportTable> Shrinkage(DateOnly? from, DateOnly? to, AdjustmentReason? reason)
    {
        var first = await adjustments.Shrinkage(from, to, reason, 1);
        var all = await All(async p => { var m = p == 1 ? first : await adjustments.Shrinkage(from, to, reason, p); return (m.Rows, m.HasNext); });
        var t = new ExportTable { Sheet = "الهالك والعجز", Title = "تقرير الفاقد والتسويات", Columns = [Text("الرقم"), Date("التاريخ"), Text("الدفعة"), Text("المادة"), Kg("الكمية كجم"), Money("التكلفة ج.م"), Text("السبب"), Text("التفاصيل")] };
        F(t, "من", first.From); F(t, "إلى", first.To); F(t, "السبب", reason == null ? null : Labels.Stock(reason.Value));
        foreach (var x in first.Totals) t.Notes.Add($"{x.Label}: {x.Count} حركة — {x.Kg:#,##0.000} كجم — {x.Value:#,##0.00} ج.م");
        foreach (var r in all) t.Rows.Add([r.Number, r.Date, r.BatchNumber, r.ItemName, r.Kg, r.Cost, Labels.Stock(r.Reason), r.ReasonText]);
        return Cap(t);
    }

    // finance=false (Employee): purchase price / supplier columns are removed, exactly like the screen.
    public async Task<ExportTable> LowStock(string? q, MaterialStage? stage, string? category, bool finance)
    {
        var first = await alerts.LowStock(q, stage, category, 1, finance);
        var all = await All(async p => { var m = p == 1 ? first : await alerts.LowStock(q, stage, category, p, finance); return (m.Rows, m.HasNext); });
        var t = new ExportTable
        {
            Sheet = "نواقص المخزون", Title = "نواقص المخزون", ShowTotals = false,
            Columns = [Text("الكود"), Text("المادة"), Text("التصنيف"), Text("المرحلة"), Kg("الرصيد كجم", false), Kg("الحد الأدنى كجم", false), Kg("حد إعادة الطلب كجم", false), Kg("الكمية المقترحة كجم", false), Cost("آخر سعر شراء"), new ExportColumn("آخر مورد", ExportKind.Text, true), new ExportColumn("تاريخ آخر شراء", ExportKind.Date, true)]
        };
        F(t, "بحث", q); F(t, "المرحلة", stage == null ? null : Labels.Name(stage)); F(t, "التصنيف", category);
        foreach (var r in all) t.Rows.Add([r.Code, r.Name, r.Category, Labels.Name(r.Stage), r.CurrentKg, r.MinStockKg, r.ReorderKg, r.SuggestedKg, r.LastPrice, r.LastSupplier, r.LastPurchaseDate]);
        return Cap(t);
    }

    public async Task<ExportTable> Returns(DocumentKind kind, string? q, DateOnly? from, DateOnly? to)
    {
        var all = await All(p => returns.List(kind, q, from, to, p));
        var sale = kind == DocumentKind.SaleReturn;
        var t = new ExportTable { Sheet = sale ? "مرتجعات المبيعات" : "مرتجعات المشتريات", Title = sale ? "مرتجعات المبيعات (إشعارات دائن)" : "مرتجعات المشتريات (إشعارات مدين)", Columns = [Text("الرقم"), Date("التاريخ"), Text(sale ? "العميل" : "المورد"), Text("المستند الأصلي"), Text("الحالة"), Kg("الكمية كجم"), Money("الإجمالي ج.م")] };
        F(t, "من", from); F(t, "إلى", to); F(t, "بحث", q);
        foreach (var r in all) t.Rows.Add([r.Number, r.Date, r.PartyName, r.OriginalNumber, r.Status == DocumentStatus.Cancelled ? "ملغى" : "معتمد", r.Kg, r.Total]);
        return Cap(t);
    }

    public async Task<ExportTable> ReturnsReport(DocumentKind kind, DateOnly? from, DateOnly? to, int? partyId, int? itemId, ReturnReason? reason)
    {
        var first = await returns.Report(kind, from, to, partyId, itemId, reason, 1);
        var all = await All(async p => { var m = p == 1 ? first : await returns.Report(kind, from, to, partyId, itemId, reason, p); return (m.Rows, m.HasNext); });
        var sale = kind == DocumentKind.SaleReturn;
        var t = new ExportTable { Sheet = "تقرير المرتجعات", Title = sale ? "تقرير مرتجعات المبيعات" : "تقرير مرتجعات المشتريات", Columns = [Text("الرقم"), Date("التاريخ"), Text("الطرف"), Text("المستند الأصلي"), Text("المادة"), Kg("الكمية كجم"), Money("القيمة ج.م"), Money("التكلفة ج.م"), Text("الحالة"), Text("السبب")] };
        F(t, "من", first.From); F(t, "إلى", first.To); F(t, "السبب", reason?.ToString());
        t.Notes.Add($"إجمالي المرتجع: {first.ReturnedValue:#,##0.00} ج.م من أصل {first.OriginalValue:#,##0.00} ج.م");
        foreach (var r in all) t.Rows.Add([r.Number, r.Date, r.PartyName, r.OriginalNumber, r.ItemName, r.Quantity, r.Total, r.Cost, r.Condition == ReturnCondition.Damaged ? "تالف" : "سليم", r.Reason.ToString()]);
        return Cap(t);
    }

    public async Task<ExportTable> Orders(OrderKind kind, OrderStatus? status, string? q, DateOnly? from, DateOnly? to, string? view)
    {
        var all = await All(async p => { var m = await orders.List(kind, status, q, from, to, view, p); return (m.Rows, m.HasNext); });
        var title = kind switch { OrderKind.Quotation => "عروض الأسعار", OrderKind.SalesOrder => "أوامر البيع", _ => "أوامر الشراء" };
        var t = new ExportTable { Sheet = title, Title = title, Columns = [Text("الرقم"), Date("التاريخ"), Text(kind == OrderKind.PurchaseOrder ? "المورد" : "العميل"), Date(kind == OrderKind.Quotation ? "صالح حتى" : "التاريخ المتوقع"), Text("الحالة"), Kg("المطلوب كجم"), Kg("المنفذ كجم"), new ExportColumn("نسبة التنفيذ %", ExportKind.Percent), Money("الإجمالي ج.م")] };
        F(t, "الحالة", status == null ? null : Labels.Order(status.Value)); F(t, "من", from); F(t, "إلى", to); F(t, "بحث", q); F(t, "العرض", view);
        foreach (var r in all) t.Rows.Add([r.Number, r.Date, r.PartyName, kind == OrderKind.Quotation ? r.ValidUntil : r.ExpectedDate, Labels.Order(r.Status), r.OrderedKg, r.FulfilledKg, r.Percent, r.Total]);
        return Cap(t);
    }

    // ---------- string table (report services) -> typed columns ----------
    private static readonly string[] FinanceWords = ["تكلفة", "ربح", "هامش", "إيراد", "ج.م", "القيمة", "المبلغ", "الصافي", "الرصيد", "المدفوع", "المخصوم", "المتبقي", "السلفة", "سعر", "متوسط", "فرق"];
    private static readonly string[] MoneyWords = ["ج.م", "المبلغ", "القيمة", "الصافي", "الرصيد", "المدفوع", "المخصوم", "المتبقي", "السلفة", "تكلفة", "سعر", "متوسط", "فرق", "إيراد", "ربح"];
    private static readonly string[] DateWords = ["التاريخ", "اليوم", "الاستحقاق", "من", "إلى", "تاريخ"];

    private static bool Blank(string v) => string.IsNullOrWhiteSpace(v) || v is "—" or "-";
    private static bool Number(string v, out decimal d) =>
        decimal.TryParse(v, NumberStyles.Number, CultureInfo.CurrentCulture, out d) || decimal.TryParse(v, NumberStyles.Number, Inv, out d);
    private static bool Day(string v, out DateOnly d) =>
        DateOnly.TryParse(v, CultureInfo.CurrentCulture, out d) || DateOnly.TryParseExact(v, "yyyy-MM-dd", Inv, DateTimeStyles.None, out d);

    // Report services return display strings. Columns whose header says kg / money / % / date and whose every non-blank value parses are exported as real
    // numbers or dates with the matching number format; everything else stays text. Columns named like cost / price / revenue / profit are Finance columns.
    public static void FromStrings(ExportTable t, string[] headers, List<string[]> rows)
    {
        var kinds = new ExportKind[headers.Length];
        for (var c = 0; c < headers.Length; c++)
        {
            var h = headers[c];
            var values = rows.Select(r => c < r.Length ? r[c] : "").Where(v => !Blank(v)).ToList();
            var kind = ExportKind.Text;
            if (values.Count > 0 && DateWords.Any(w => h.Contains(w)) && values.All(v => Day(v, out _))) kind = ExportKind.Date;
            else if (values.Count > 0 && (h.Contains("كجم") || h.Contains('%') || MoneyWords.Any(w => h.Contains(w)) || h.Contains("ساعات") || h.Contains("نسبة")) && values.All(v => Number(v, out _)))
                kind = h.Contains('%') || h.Contains("نسبة") ? ExportKind.Percent
                    : h.Contains("/ كجم") || h.Contains("للكجم") ? ExportKind.UnitCost
                    : h.Contains("كجم") && !h.Contains("ج.م") && !h.Contains("تكلفة") ? ExportKind.Kg
                    : h.Contains("ساعات") ? ExportKind.Number : ExportKind.Money;
            kinds[c] = kind;
            var finance = FinanceWords.Any(w => h.Contains(w));
            var total = kind is ExportKind.Money or ExportKind.Kg && !h.Contains("متوسط") && !h.Contains("/ كجم") && !h.Contains("هامش") && !h.Contains("فرق");
            t.Columns.Add(new ExportColumn(h, kind, finance, total));
        }
        foreach (var r in rows)
        {
            var cells = new object?[headers.Length];
            for (var c = 0; c < headers.Length; c++)
            {
                var v = c < r.Length ? r[c] : "";
                cells[c] = Blank(v) ? null : kinds[c] switch
                {
                    ExportKind.Date => Day(v, out var d) ? d : v,
                    ExportKind.Text => v,
                    _ => Number(v, out var n) ? n : v
                };
            }
            t.Rows.Add(cells);
        }
    }
}
