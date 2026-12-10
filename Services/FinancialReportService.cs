using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// TASK-052: trial balance, income statement, balance sheet, general ledger report and the GL / sales-COGS profit
// consistency panel. Read-only; every figure comes from posted journal lines (TASK-051) and drills down to
// /Accounting/Ledger (account statement) and /Accounting/Entry. Finance policy only (controller).
public class FinancialReportService(ApplicationDbContext db, JournalPostingService journal)
{
    private const int PageSize = 50;

    // Lines of all entries except the year-end closing entries and their reversals (P&L reports show the result
    // before closing; the balance sheet shows it as current-period profit until the year is closed).
    private IQueryable<JournalLine> Lines(bool includeClosing = true) => includeClosing ? db.Set<JournalLine>()
        : db.Set<JournalLine>().Where(x => x.JournalEntry.SourceType != JournalSourceType.YearClosing
            && (x.JournalEntry.OriginalSourceType == null || x.JournalEntry.OriginalSourceType != JournalSourceType.YearClosing));

    private async Task Resolve(StatementViewModel m, StatementFilter f)
    {
        m.ActivatedOn = (await journal.Settings()).ActivatedOn;
        m.Years = await db.Set<FiscalYear>().AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync();
        m.Periods = await db.Set<FiscalPeriod>().AsNoTracking().OrderByDescending(x => x.StartDate).ToListAsync();
        var today = BusinessClock.Today;
        if (f.PeriodId is { } pid && m.Periods.SingleOrDefault(x => x.Id == pid) is { } period)
        {
            (m.From, m.To, m.PeriodId, m.RangeLabel) = (period.StartDate, period.EndDate, pid, "الفترة " + period.Name);
            return;
        }
        if (f.YearId is { } yid && m.Years.SingleOrDefault(x => x.Id == yid) is { } year)
        {
            (m.From, m.To, m.YearId, m.RangeLabel) = (year.StartDate, year.EndDate, yid, "السنة المالية " + year.Name);
            return;
        }
        m.To = f.To ?? today;
        m.From = f.From ?? new DateOnly(m.To.Year, 1, 1);
        Rules.Require(m.From <= m.To, "تاريخ البداية يجب ألا يتجاوز تاريخ النهاية");
        m.RangeLabel = $"من {m.From:yyyy/MM/dd} إلى {m.To:yyyy/MM/dd}";
    }

    // Opening (before from) and movement (from..to) per account.
    private async Task<Dictionary<int, (decimal Opening, decimal Debit, decimal Credit)>> Activity(DateOnly from, DateOnly to, bool includeClosingInRange)
    {
        var q = db.Set<JournalLine>().Where(x => x.JournalEntry.Date <= to);
        if (!includeClosingInRange)
            q = q.Where(x => x.JournalEntry.Date < from || (x.JournalEntry.SourceType != JournalSourceType.YearClosing
                && (x.JournalEntry.OriginalSourceType == null || x.JournalEntry.OriginalSourceType != JournalSourceType.YearClosing)));
        var rows = await q.GroupBy(x => x.AccountId).Select(g => new
        {
            g.Key,
            Opening = g.Sum(x => x.JournalEntry.Date < from ? x.Debit - x.Credit : 0),
            Debit = g.Sum(x => x.JournalEntry.Date >= from ? x.Debit : 0),
            Credit = g.Sum(x => x.JournalEntry.Date >= from ? x.Credit : 0)
        }).ToListAsync();
        return rows.ToDictionary(x => x.Key, x => (x.Opening, x.Debit, x.Credit));
    }

    private static (decimal Dr, decimal Cr) Split(decimal net) => net >= 0 ? (net, 0) : (0, -net);

    // ------------------------------------------------------------------ trial balance

    public async Task<TrialBalanceViewModel> TrialBalance(StatementFilter f, bool hideZero, bool leafOnly, bool excludeClosing)
    {
        var m = new TrialBalanceViewModel { HideZero = hideZero, LeafOnly = leafOnly, ExcludeClosing = excludeClosing };
        await Resolve(m, f);
        var activity = await Activity(m.From, m.To, !excludeClosing);
        var accounts = await db.Set<Account>().AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        var children = accounts.ToLookup(x => x.ParentId);
        var rows = new List<TrialBalanceRow>();
        (decimal Opening, decimal Debit, decimal Credit) Visit(Account a, int depth)
        {
            var index = rows.Count;
            rows.Add(null!);
            var own = activity.GetValueOrDefault(a.Id);
            var total = own;
            foreach (var c in children[a.Id])
            {
                var t = Visit(c, depth + 1);
                total = (total.Opening + t.Opening, total.Debit + t.Debit, total.Credit + t.Credit);
            }
            var (od, oc) = Split(total.Opening);
            var (cd, cc) = Split(total.Opening + total.Debit - total.Credit);
            rows[index] = new TrialBalanceRow(a.Id, a.Code, a.NameAr, a.Type, depth, a.IsPosting, od, oc, total.Debit, total.Credit, cd, cc);
            return total;
        }
        foreach (var root in children[null]) Visit(root, 0);
        var leaves = rows.Where(x => x.IsPosting).ToList();
        m.OpeningDebit = leaves.Sum(x => x.OpeningDebit);
        m.OpeningCredit = leaves.Sum(x => x.OpeningCredit);
        m.MovementDebit = leaves.Sum(x => x.MovementDebit);
        m.MovementCredit = leaves.Sum(x => x.MovementCredit);
        m.ClosingDebit = leaves.Sum(x => x.ClosingDebit);
        m.ClosingCredit = leaves.Sum(x => x.ClosingCredit);
        m.Rows = rows.Where(x => (!leafOnly || x.IsPosting) && (!hideZero || !x.IsZero)).ToList();
        return m;
    }

    // ------------------------------------------------------------------ income statement

    private async Task<Dictionary<int, decimal>> ProfitAndLoss(DateOnly from, DateOnly to) => await Lines(includeClosing: false)
        .Where(x => x.JournalEntry.Date >= from && x.JournalEntry.Date <= to && (x.Account.Type == AccountType.Revenue || x.Account.Type == AccountType.Expense))
        .GroupBy(x => x.AccountId).Select(g => new { g.Key, Net = g.Sum(x => x.Debit - x.Credit) }).ToDictionaryAsync(x => x.Key, x => x.Net);

    public async Task<IncomeStatementViewModel> IncomeStatement(StatementFilter f, string? compare)
    {
        var m = new IncomeStatementViewModel { Compare = compare is "none" or "lastYear" ? compare : "previous" };
        await Resolve(m, f);
        if (m.Compare == "previous")
        {
            var days = m.To.DayNumber - m.From.DayNumber;
            var isMonths = m.From.Day == 1 && m.To.AddDays(1).Day == 1;
            if (isMonths)
            {
                var months = (m.To.Year - m.From.Year) * 12 + m.To.Month - m.From.Month + 1;
                (m.CompareFrom, m.CompareTo) = (m.From.AddMonths(-months), m.From.AddDays(-1));
            }
            else (m.CompareFrom, m.CompareTo) = (m.From.AddDays(-days - 1), m.From.AddDays(-1));
        }
        else if (m.Compare == "lastYear") (m.CompareFrom, m.CompareTo) = (m.From.AddYears(-1), m.To.AddYears(-1));

        var s = await journal.Settings();
        var accounts = await db.Set<Account>().AsNoTracking().ToDictionaryAsync(x => x.Id);
        var current = await ProfitAndLoss(m.From, m.To);
        var previous = m.CompareFrom is { } cf ? await ProfitAndLoss(cf, m.CompareTo!.Value) : [];
        // Cost of sales = every expense account under the top-level header of the mapped COGS account.
        var root = accounts[s.CogsAccountId];
        while (root.ParentId is { } p) root = accounts[p];
        var deductions = new HashSet<int> { s.SalesReturnsAccountId, s.SalesDiscountsAccountId };
        foreach (var id in current.Keys.Union(previous.Keys).Where(id => current.GetValueOrDefault(id) != 0 || previous.GetValueOrDefault(id) != 0)
                     .OrderBy(id => accounts[id].Code))
        {
            var a = accounts[id];
            var credit = a.Type == AccountType.Revenue && !deductions.Contains(id);
            IncomeRow Row() => new(id, a.Code, a.NameAr, credit ? -current.GetValueOrDefault(id) : current.GetValueOrDefault(id),
                m.HasCompare ? (credit ? -previous.GetValueOrDefault(id) : previous.GetValueOrDefault(id)) : null);
            if (id == s.SalesRevenueAccountId) m.Sales.Rows.Add(Row());
            else if (deductions.Contains(id)) m.SalesDeductions.Rows.Add(Row());
            else if (a.Type == AccountType.Revenue) m.OtherRevenue.Rows.Add(Row());
            else if (a.Code.StartsWith(root.Code)) m.CostOfSales.Rows.Add(Row());
            else m.Operating.Rows.Add(Row());
        }
        return m;
    }

    // ------------------------------------------------------------------ balance sheet

    public async Task<BalanceSheetViewModel> BalanceSheet(DateOnly? asOf)
    {
        var m = new BalanceSheetViewModel { AsOf = asOf ?? BusinessClock.Today, ActivatedOn = (await journal.Settings()).ActivatedOn };
        var balances = await db.Set<JournalLine>().Where(x => x.JournalEntry.Date <= m.AsOf).GroupBy(x => x.AccountId)
            .Select(g => new { g.Key, Net = g.Sum(x => x.Debit - x.Credit) }).ToDictionaryAsync(x => x.Key, x => x.Net);
        var accounts = await db.Set<Account>().AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        var children = accounts.ToLookup(x => x.ParentId);
        List<BalanceRow> Tree(AccountType type, int sign, out decimal total)
        {
            var rows = new List<BalanceRow>();
            decimal Visit(Account a, int depth)
            {
                var index = rows.Count;
                rows.Add(null!);
                var amount = sign * balances.GetValueOrDefault(a.Id) + children[a.Id].Sum(c => Visit(c, depth + 1));
                rows[index] = new BalanceRow(a.Id, a.Code, a.NameAr, depth, a.IsPosting, amount);
                return amount;
            }
            total = children[null].Where(x => x.Type == type).Sum(r => Visit(r, 0));
            // Hide rows with no balance (and no non-zero child).
            return rows.Where(x => x.Amount != 0 || rows.Any(c => c.Code.StartsWith(x.Code) && c.Code != x.Code && c.Amount != 0)).ToList();
        }
        m.Assets = Tree(AccountType.Asset, 1, out var assets);
        m.Liabilities = Tree(AccountType.Liability, -1, out var liabilities);
        m.Equity = Tree(AccountType.Equity, -1, out var equity);
        (m.TotalAssets, m.TotalLiabilities, m.TotalEquity) = (assets, liabilities, equity);
        var pl = accounts.Where(x => x.Type is AccountType.Revenue or AccountType.Expense).Select(x => x.Id).ToHashSet();
        m.CurrentProfit = -balances.Where(x => pl.Contains(x.Key)).Sum(x => x.Value);
        var lastClosed = await db.Set<FiscalYear>().Where(x => x.Status == FiscalYearStatus.Closed && x.EndDate <= m.AsOf).MaxAsync(x => (DateOnly?)x.EndDate);
        m.ProfitSince = lastClosed?.AddDays(1) ?? m.ActivatedOn ?? m.AsOf;
        return m;
    }

    // ------------------------------------------------------------------ general ledger report

    public async Task<GeneralLedgerReportViewModel> GeneralLedger(StatementFilter f, string? prefix, int page)
    {
        var m = new GeneralLedgerReportViewModel { Prefix = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim(), Page = Math.Max(1, page) };
        await Resolve(m, f);
        Rules.Require(m.Prefix == null || m.Prefix.All(char.IsAsciiDigit), "كود الحساب أرقام فقط");
        var activity = await Activity(m.From, m.To, true);
        var accounts = await db.Set<Account>().AsNoTracking().Where(x => x.IsPosting && (m.Prefix == null || x.Code.StartsWith(m.Prefix))).OrderBy(x => x.Code).ToListAsync();
        var used = accounts.Where(a => activity.TryGetValue(a.Id, out var v) && (v.Opening != 0 || v.Debit != 0 || v.Credit != 0)).ToList();
        m.TotalAccounts = used.Count;
        foreach (var a in used.Skip((m.Page - 1) * PageSize).Take(PageSize))
        {
            var v = activity[a.Id];
            var section = new LedgerAccountSection { AccountId = a.Id, Code = a.Code, Name = a.NameAr, Opening = v.Opening };
            var running = v.Opening;
            var lines = await db.Set<JournalLine>().AsNoTracking().Where(x => x.AccountId == a.Id && x.JournalEntry.Date >= m.From && x.JournalEntry.Date <= m.To)
                .OrderBy(x => x.JournalEntry.Date).ThenBy(x => x.JournalEntryId).ThenBy(x => x.Id)
                .Select(x => new { x.JournalEntryId, x.JournalEntry.Number, x.JournalEntry.Date, Description = x.Description == "" ? x.JournalEntry.Description : x.Description,
                    Party = x.Party != null ? x.Party.Name : null, x.Debit, x.Credit, x.JournalEntry.SourceType, x.JournalEntry.OriginalSourceType, x.JournalEntry.SourceId }).ToListAsync();
            foreach (var r in lines)
            {
                running += r.Debit - r.Credit;
                var type = r.SourceType == JournalSourceType.Reversal ? r.OriginalSourceType!.Value : r.SourceType;
                section.Rows.Add(new LedgerRow(r.JournalEntryId, r.Number, r.Date, r.Description, r.Party, r.Debit, r.Credit, running,
                    type == JournalSourceType.YearClosing ? "/Fiscal" : AccountingService.SourceUrl(type, r.SourceId), Labels.Journal(r.SourceType)));
            }
            section.Closing = running;
            m.Sections.Add(section);
        }
        return m;
    }

    // ------------------------------------------------------------------ profit consistency panel

    // Compares the GL gross profit (sales revenue account − COGS account) with the existing sales-COGS gross profit
    // report rule (finalized sales by document date, saved allocation costs) and quantifies the known differences.
    public async Task<ProfitConsistencyViewModel> Consistency(StatementFilter f)
    {
        var m = new ProfitConsistencyViewModel();
        await Resolve(m, f);
        var s = await journal.Settings();
        var gl = await Lines(includeClosing: false)
            .Where(x => x.JournalEntry.Date >= m.From && x.JournalEntry.Date <= m.To && (x.AccountId == s.SalesRevenueAccountId || x.AccountId == s.SalesDiscountsAccountId || x.AccountId == s.CogsAccountId))
            .Select(x => new { x.AccountId, Net = x.Debit - x.Credit, x.JournalEntry.SourceType, x.JournalEntry.OriginalSourceType, x.JournalEntry.SourceId }).ToListAsync();
        // TASK-054 sales are posted gross with the discount in its own account; operational revenue is NET, so the GL side
        // compares revenue net of sales discounts.
        m.GlRevenue = -gl.Where(x => x.AccountId == s.SalesRevenueAccountId || x.AccountId == s.SalesDiscountsAccountId).Sum(x => x.Net);
        m.GlCogs = gl.Where(x => x.AccountId == s.CogsAccountId).Sum(x => x.Net);

        var sales = await db.Set<MaterialDocumentLine>().AsNoTracking()
            .Where(x => x.Document.Kind == DocumentKind.Sale && x.Document.Status == DocumentStatus.Finalized && x.Document.Date >= m.From && x.Document.Date <= m.To)
            .Select(x => new { x.Document.Date, x.Total, Cost = x.Allocations.Sum(a => a.Cost) }).ToListAsync();
        m.OperationalRevenue = sales.Sum(x => x.Total);
        // TASK-055: returned cost (good and damaged) leaves COGS on the return date; returned revenue is booked to the
        // sales-returns account, not the revenue account, so only the cost side enters this comparison.
        var returnCosts = await db.Set<DocumentReturnLine>().AsNoTracking()
            .Where(x => x.DocumentLine.Document.Kind == DocumentKind.SaleReturn && x.DocumentLine.Document.Status == DocumentStatus.Finalized && x.DocumentLine.Document.Date >= m.From && x.DocumentLine.Document.Date <= m.To)
            .Select(x => new { x.DocumentLine.Document.Date, x.Cost }).ToListAsync();
        m.OperationalCogs = sales.Sum(x => x.Cost) - returnCosts.Sum(x => x.Cost);

        // GL gross profit per line: revenue credit and COGS debit both reduce/increase (credit − debit).
        decimal GrossOf(Func<JournalSourceType, JournalSourceType?, bool> match) => -gl.Where(x => match(x.SourceType, x.OriginalSourceType)).Sum(x => x.Net);
        var saleEntryIds = gl.Where(x => x.SourceType == JournalSourceType.Sale && x.SourceId != null).Select(x => x.SourceId!.Value).Distinct().ToList();
        var cancelled = (await db.Documents.Where(x => saleEntryIds.Contains(x.Id) && x.Status == DocumentStatus.Cancelled).Select(x => x.Id).ToListAsync()).ToHashSet();
        var cancelledGross = -gl.Where(x => x.SourceType == JournalSourceType.Sale && x.SourceId != null && cancelled.Contains(x.SourceId.Value)).Sum(x => x.Net);
        var reversals = GrossOf((t, o) => t == JournalSourceType.Reversal && o == JournalSourceType.Sale);
        var returnEntryIds = gl.Where(x => x.SourceType == JournalSourceType.SalesReturn && x.SourceId != null).Select(x => x.SourceId!.Value).Distinct().ToList();
        var cancelledReturns = (await db.Documents.Where(x => returnEntryIds.Contains(x.Id) && x.Status == DocumentStatus.Cancelled).Select(x => x.Id).ToListAsync()).ToHashSet();
        var cancelledReturnGross = -gl.Where(x => x.SourceType == JournalSourceType.SalesReturn && x.SourceId != null && cancelledReturns.Contains(x.SourceId.Value)).Sum(x => x.Net)
            + GrossOf((t, o) => t == JournalSourceType.Reversal && o == JournalSourceType.SalesReturn);
        var other = GrossOf((t, o) => t != JournalSourceType.Sale && t != JournalSourceType.SalesReturn && !(t == JournalSourceType.Reversal && (o == JournalSourceType.Sale || o == JournalSourceType.SalesReturn)));
        var preCutover = s.ActivatedOn is { } activated ? sales.Where(x => x.Date < activated).Sum(x => x.Total - x.Cost) + returnCosts.Where(x => x.Date < activated).Sum(x => x.Cost) : m.OperationalGross;
        m.Items.Add(new("قيود بيع لفواتير أُلغيت لاحقاً (التقرير التشغيلي يستبعد الملغى حسب حالته الحالية)", -cancelledGross));
        m.Items.Add(new("قيود عكس إلغاء المبيعات بتاريخ الإلغاء داخل الفترة (التقرير التشغيلي لا يسجل عكساً)", -reversals));
        m.Items.Add(new("قيود مرتجعات مبيعات أُلغيت وعكسها داخل الفترة (التقرير التشغيلي يستبعد المرتجع الملغى)", -cancelledReturnGross));
        m.Items.Add(new("قيود يدوية أو أخرى على حسابي المبيعات وتكلفة المبيعات", -other));
        m.Items.Add(new(s.ActivatedOn == null ? "المحاسبة غير مفعلة: كل مبيعات الفترة خارج دفتر الأستاذ" : $"مبيعات قبل تفعيل المحاسبة ({s.ActivatedOn:yyyy/MM/dd}) — أرصدتها داخل القيد الافتتاحي", preCutover));

        var income = await IncomeStatement(new StatementFilter { From = m.From, To = m.To }, "none");
        m.IncomeStatementGross = income.GrossProfit;
        m.IncomeStatementNet = income.NetProfit;
        return m;
    }

    // ------------------------------------------------------------------ dashboard

    // Current fiscal period net profit and cash position; null while accounting is not activated.
    public async Task<FinanceSnapshot?> Snapshot()
    {
        var s = await journal.Settings();
        if (s.ActivatedOn == null) return null;
        var today = BusinessClock.Today;
        var period = await db.Set<FiscalPeriod>().AsNoTracking().SingleOrDefaultAsync(x => x.StartDate <= today && x.EndDate >= today);
        var from = period?.StartDate ?? new DateOnly(today.Year, today.Month, 1);
        var to = period?.EndDate ?? today;
        var pl = await ProfitAndLoss(from, to);
        var cashAccounts = await db.Set<CashAccount>().Where(x => x.LinkedAccountId != null).Select(x => x.LinkedAccountId!.Value).ToListAsync();
        return new FinanceSnapshot
        {
            PeriodName = period?.Name ?? FiscalService.PeriodName(from), From = from, To = to, NetProfit = -pl.Values.Sum(),
            Cash = await db.Set<JournalLine>().Where(x => cashAccounts.Contains(x.AccountId)).SumAsync(x => x.Debit - x.Credit)
        };
    }
}
