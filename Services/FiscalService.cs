using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// TASK-052: fiscal years (calendar years of 12 monthly periods, no overlaps, no gaps), period closing / locking /
// reopening with an audit log, and year-end closing into retained earnings. Every change runs inside
// PostingService (Serializable + sp_getapplock "FactoryPosting"), so closing and posting never interleave.
public class FiscalService(ApplicationDbContext db, PostingService posting, JournalPostingService journal, IHttpContextAccessor accessor)
{
    private string User => accessor.HttpContext?.User.Identity?.Name ?? "system";

    // Invariant so names match the migration seed ("2025/01") whatever the server culture.
    public static string PeriodName(DateOnly start) => start.ToString("yyyy'/'MM", System.Globalization.CultureInfo.InvariantCulture);

    private static FiscalYear NewYear(int year)
    {
        var start = new DateOnly(year, 1, 1);
        var y = new FiscalYear { Name = year.ToString(System.Globalization.CultureInfo.InvariantCulture),StartDate = start, EndDate = new DateOnly(year, 12, 31) };
        for (var m = 0; m < 12; m++)
        {
            var s = start.AddMonths(m);
            y.Periods.Add(new FiscalPeriod { Number = m + 1, Name = PeriodName(s), StartDate = s, EndDate = s.AddMonths(1).AddDays(-1) });
        }
        return y;
    }

    private void Log(FiscalYear year, FiscalPeriod? period, PeriodAction action, string from, string to, string reason = "", JournalEntry? entry = null) =>
        db.Add(new PeriodStatusLog { FiscalYear = year, FiscalPeriod = period, Action = action, FromStatus = from, ToStatus = to, Reason = (reason ?? "").Trim(), JournalEntry = entry });

    // Inside the caller's transaction: makes sure every calendar year from the first to the last date has a fiscal year,
    // filling any gap so years stay contiguous. Used by the accounting cutover ("seed the fiscal year of the cutover date").
    internal async Task EnsureYears(DateOnly from, DateOnly to)
    {
        var existing = await db.Set<FiscalYear>().Select(x => new { x.StartDate, x.EndDate }).ToListAsync();
        Rules.Require(existing.All(x => x.StartDate.Month == 1 && x.StartDate.Day == 1 && x.EndDate == new DateOnly(x.StartDate.Year, 12, 31)),
            "السنوات المالية الحالية ليست سنوات ميلادية؛ أنشئ السنة المطلوبة يدوياً");
        var years = existing.Select(x => x.StartDate.Year).ToHashSet();
        var first = Math.Min(from.Year, years.Count == 0 ? from.Year : years.Min());
        var last = Math.Max(to.Year, years.Count == 0 ? to.Year : years.Max());
        for (var y = first; y <= last; y++)
            if (!years.Contains(y))
            {
                var year = NewYear(y);
                db.Add(year);
                Log(year, null, PeriodAction.YearCreated, "", nameof(FiscalYearStatus.Open), "إنشاء تلقائي مع تفعيل المحاسبة");
            }
        await db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ read

    public async Task<FiscalIndexViewModel> Index(int? yearId)
    {
        var model = new FiscalIndexViewModel
        {
            ActivatedOn = (await journal.Settings()).ActivatedOn,
            Years = await db.Set<FiscalYear>().AsNoTracking().OrderByDescending(x => x.StartDate)
                .Select(x => new FiscalYearRow(x.Id, x.Name, x.StartDate, x.EndDate, x.Status, x.Periods.Count(p => p.Status == FiscalPeriodStatus.Open), x.ClosingEntryId)).ToListAsync()
        };
        var today = BusinessClock.Today;
        var selected = yearId ?? model.Years.FirstOrDefault(x => x.StartDate <= today && x.EndDate >= today)?.Id ?? model.Years.FirstOrDefault()?.Id;
        if (selected == null) return model;
        model.Year = await db.Set<FiscalYear>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == selected);
        if (model.Year == null) return model;
        model.Periods = await db.Set<FiscalPeriod>().AsNoTracking().Where(x => x.FiscalYearId == selected).OrderBy(x => x.Number).ToListAsync();
        model.Log = await db.Set<PeriodStatusLog>().AsNoTracking().Where(x => x.FiscalYearId == selected).OrderByDescending(x => x.Id).Take(50)
            .Select(x => new PeriodLogRow(x.CreatedAt, x.CreatedBy, x.FiscalPeriod != null ? x.FiscalPeriod.Name : null, x.Action, x.FromStatus, x.ToStatus, x.Reason, x.JournalEntryId)).ToListAsync();
        model.ClosingEntryNumber = model.Year.ClosingEntryId == null ? null
            : await db.Set<JournalEntry>().Where(x => x.Id == model.Year.ClosingEntryId).Select(x => x.Number).SingleAsync();
        return model;
    }

    // ------------------------------------------------------------------ years

    public Task<int> CreateNextYear() => posting.Atomic(async () =>
    {
        var s = await journal.Settings();
        Rules.Require(s.ActivatedOn != null, "فعّل المحاسبة أولاً؛ السنة المالية الأولى تُنشأ تلقائياً مع التفعيل");
        var last = await db.Set<FiscalYear>().OrderByDescending(x => x.EndDate).FirstOrDefaultAsync();
        var year = NewYear(last == null ? BusinessClock.Today.Year : last.EndDate.Year + 1);
        Rules.Require(last == null || year.StartDate == last.EndDate.AddDays(1), "السنة الجديدة يجب أن تبدأ في اليوم التالي لنهاية السنة السابقة");
        Rules.Require(year.StartDate.Year <= BusinessClock.Today.Year + 1, "يمكن إنشاء السنة التالية فقط (حتى السنة القادمة)");
        db.Add(year);
        Log(year, null, PeriodAction.YearCreated, "", nameof(FiscalYearStatus.Open));
        await db.SaveChangesAsync();
        return year.Id;
    });

    // ------------------------------------------------------------------ periods

    private async Task<FiscalPeriod> LoadPeriod(int id)
    {
        var p = await db.Set<FiscalPeriod>().Include(x => x.FiscalYear).SingleOrDefaultAsync(x => x.Id == id);
        Rules.Require(p != null, "الفترة غير موجودة");
        return p!;
    }

    public Task<int> ClosePeriod(int id) => posting.Atomic(async () =>
    {
        var p = await LoadPeriod(id);
        Rules.Require(p.FiscalYear.Status == FiscalYearStatus.Open, "السنة المالية مقفلة");
        Rules.Require(p.Status == FiscalPeriodStatus.Open, "الفترة ليست مفتوحة");
        Rules.Require(p.EndDate < BusinessClock.Today, $"لا يمكن إقفال الفترة {p.Name} قبل انتهائها");
        var earlier = await db.Set<FiscalPeriod>().Where(x => x.StartDate < p.StartDate && x.Status == FiscalPeriodStatus.Open).OrderBy(x => x.StartDate).Select(x => x.Name).FirstOrDefaultAsync();
        Rules.Require(earlier == null, $"أقفل الفترة {earlier} أولاً؛ الفترات تُقفل بالترتيب");
        p.Status = FiscalPeriodStatus.Closed;
        p.ClosedAt = DateTime.UtcNow;
        p.ClosedBy = User;
        Log(p.FiscalYear, p, PeriodAction.PeriodClosed, nameof(FiscalPeriodStatus.Open), nameof(FiscalPeriodStatus.Closed));
        return p.Id;
    });

    public Task<int> LockPeriod(int id) => posting.Atomic(async () =>
    {
        var p = await LoadPeriod(id);
        Rules.Require(p.Status == FiscalPeriodStatus.Closed, "أقفل الفترة أولاً ثم اقفلها نهائياً");
        p.Status = FiscalPeriodStatus.Locked;
        Log(p.FiscalYear, p, PeriodAction.PeriodLocked, nameof(FiscalPeriodStatus.Closed), nameof(FiscalPeriodStatus.Locked));
        return p.Id;
    });

    private static string RequireReason(string? reason)
    {
        reason = (reason ?? "").Trim();
        Rules.Require(reason.Length is > 0 and <= 1000, "السبب مطلوب (حتى ١٠٠٠ حرف)");
        return reason;
    }

    public Task<int> ReopenPeriod(PeriodReasonInput f) => posting.Atomic(async () =>
    {
        var reason = RequireReason(f.Reason);
        var p = await LoadPeriod(f.Id);
        Rules.Require(p.FiscalYear.Status == FiscalYearStatus.Open, "السنة المالية مقفلة؛ أعد فتح السنة أولاً");
        Rules.Require(p.Status == FiscalPeriodStatus.Closed, p.Status == FiscalPeriodStatus.Locked ? "الفترة مقفلة نهائياً؛ فك الإقفال النهائي أولاً" : "الفترة مفتوحة بالفعل");
        p.Status = FiscalPeriodStatus.Open;
        p.ClosedAt = null;
        p.ClosedBy = null;
        Log(p.FiscalYear, p, PeriodAction.PeriodReopened, nameof(FiscalPeriodStatus.Closed), nameof(FiscalPeriodStatus.Open), reason);
        return p.Id;
    });

    public Task<int> UnlockPeriod(PeriodReasonInput f) => posting.Atomic(async () =>
    {
        var reason = RequireReason(f.Reason);
        var p = await LoadPeriod(f.Id);
        Rules.Require(p.FiscalYear.Status == FiscalYearStatus.Open, "السنة المالية مقفلة؛ أعد فتح السنة أولاً");
        Rules.Require(p.Status == FiscalPeriodStatus.Locked, "الفترة ليست مقفلة نهائياً");
        p.Status = FiscalPeriodStatus.Closed;
        Log(p.FiscalYear, p, PeriodAction.PeriodUnlocked, nameof(FiscalPeriodStatus.Locked), nameof(FiscalPeriodStatus.Closed), reason);
        return p.Id;
    });

    // ------------------------------------------------------------------ year-end closing

    // Revenue and expense balances up to the year end. Earlier years are closed (required), so the cumulative balance
    // is this year's result and the closing entry zeroes it completely.
    private async Task<List<ClosingLine>> ProfitAndLoss(DateOnly end) => (await db.Set<JournalLine>()
        .Where(x => x.JournalEntry.Date <= end && (x.Account.Type == AccountType.Revenue || x.Account.Type == AccountType.Expense))
        .GroupBy(x => new { x.AccountId, x.Account.Code, x.Account.NameAr, x.Account.Type })
        .Select(g => new { g.Key, Balance = g.Sum(x => x.Debit - x.Credit) }).ToListAsync())
        .Where(x => x.Balance != 0).OrderBy(x => x.Key.Code).Select(x => new ClosingLine(x.Key.AccountId, x.Key.Code, x.Key.NameAr, x.Key.Type, x.Balance)).ToList();

    private async Task<List<(string Text, bool Ok)>> CloseChecks(FiscalYear year, List<FiscalPeriod> periods)
    {
        var previous = await db.Set<FiscalYear>().AsNoTracking().SingleOrDefaultAsync(x => x.EndDate == year.StartDate.AddDays(-1));
        var lastPeriod = periods.OrderBy(x => x.Number).Last();
        var open = periods.Where(x => x.Id != lastPeriod.Id && x.Status == FiscalPeriodStatus.Open).Select(x => x.Name).ToList();
        return
        [
            ("السنة مفتوحة", year.Status == FiscalYearStatus.Open),
            ($"انتهت السنة ({year.EndDate:yyyy/MM/dd})", year.EndDate < BusinessClock.Today),
            ("السنة السابقة مقفلة" + (previous == null ? " (لا توجد سنة سابقة)" : $" ({previous.Name})"), previous == null || previous.Status == FiscalYearStatus.Closed),
            (open.Count == 0 ? "كل الفترات مقفلة عدا الفترة الأخيرة" : "فترات ما زالت مفتوحة: " + string.Join("، ", open), open.Count == 0),
        ];
    }

    public async Task<YearClosePreviewViewModel?> ClosePreview(int id)
    {
        var year = await db.Set<FiscalYear>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (year == null) return null;
        var periods = await db.Set<FiscalPeriod>().AsNoTracking().Where(x => x.FiscalYearId == id).ToListAsync();
        var s = await journal.Settings();
        var lines = await ProfitAndLoss(year.EndDate);
        var re = await db.Set<Account>().AsNoTracking().SingleAsync(x => x.Id == s.RetainedEarningsAccountId);
        var checks = await CloseChecks(year, periods);
        checks.Insert(0, ("المحاسبة مفعلة", s.ActivatedOn != null));
        return new YearClosePreviewViewModel { Year = year, Checks = checks, Lines = lines, RetainedEarnings = re.Code + " — " + re.NameAr, NetProfit = -lines.Sum(x => x.Balance) };
    }

    public Task<int> CloseYear(YearCloseInput f) => posting.Idempotent(f.RequestKey, "FiscalYearClose", new { f.Id }, async () =>
    {
        var s = await journal.Settings();
        Rules.Require(s.ActivatedOn != null, "المحاسبة غير مفعلة");
        var year = await db.Set<FiscalYear>().Include(x => x.Periods).SingleOrDefaultAsync(x => x.Id == f.Id);
        Rules.Require(year != null, "السنة المالية غير موجودة");
        var failed = (await CloseChecks(year!, year!.Periods)).Where(x => !x.Ok).Select(x => x.Text).ToList();
        Rules.Require(failed.Count == 0, "لا يمكن إقفال السنة: " + string.Join(" · ", failed));
        var balances = await ProfitAndLoss(year.EndDate);
        var lines = new JournalPostingService.Lines();
        foreach (var b in balances) lines.Add(b.AccountId, -b.Balance, null, "إقفال " + b.Code + " " + b.Name);
        lines.Add(s.RetainedEarningsAccountId, balances.Sum(x => x.Balance), null, "صافي نتيجة السنة " + year.Name);
        // The last period may still be open; the closing entry is dated on the year end and the year is sealed below.
        var entry = await journal.Post(JournalSourceType.YearClosing, null, year.EndDate, "قيد إقفال السنة المالية " + year.Name, lines, requestKey: f.RequestKey, periodChecked: true);
        foreach (var p in year.Periods.Where(x => x.Status != FiscalPeriodStatus.Locked))
        {
            p.ClosedAt ??= DateTime.UtcNow;
            p.ClosedBy ??= User;
            p.Status = FiscalPeriodStatus.Locked;
        }
        year.Status = FiscalYearStatus.Closed;
        year.ClosedAt = DateTime.UtcNow;
        year.ClosedBy = User;
        year.ClosingEntry = entry;
        Log(year, null, PeriodAction.YearClosed, nameof(FiscalYearStatus.Open), nameof(FiscalYearStatus.Closed), "", entry);
        await db.SaveChangesAsync();
        return year.Id;
    });

    // Admin only (controller): deletes nothing. The closing entry gets a linked reversal and the periods return to Closed.
    public Task<int> ReopenYear(YearCloseInput f) => posting.Idempotent(f.RequestKey, "FiscalYearReopen", new { f.Id, f.Reason }, async () =>
    {
        var reason = RequireReason(f.Reason);
        var year = await db.Set<FiscalYear>().Include(x => x.Periods).SingleOrDefaultAsync(x => x.Id == f.Id);
        Rules.Require(year != null, "السنة المالية غير موجودة");
        Rules.Require(year!.Status == FiscalYearStatus.Closed, "السنة المالية مفتوحة بالفعل");
        var next = await db.Set<FiscalYear>().AsNoTracking().SingleOrDefaultAsync(x => x.StartDate == year.EndDate.AddDays(1));
        Rules.Require(next == null || next.Status == FiscalYearStatus.Open, $"أعد فتح السنة التالية ({next?.Name}) أولاً");
        JournalEntry? reversal = null;
        if (year.ClosingEntryId is { } closingId)
        {
            var closing = await db.Set<JournalEntry>().Include(x => x.Lines).SingleAsync(x => x.Id == closingId);
            Rules.Require(closing.Status == JournalStatus.Posted, "قيد الإقفال معكوس بالفعل");
            closing.Status = JournalStatus.Reversed;
            reversal = await journal.Post(JournalSourceType.Reversal, null, year.EndDate, "إعادة فتح السنة " + year.Name + ": عكس " + closing.Number,
                closing.Lines.Select(l => new JournalPostingService.Line(l.AccountId, l.Credit, l.Debit, l.PartyId, l.Description)).ToList(),
                closing, JournalSourceType.YearClosing, f.RequestKey, reason, periodChecked: true);
        }
        foreach (var p in year.Periods.Where(x => x.Status == FiscalPeriodStatus.Locked))
            p.Status = FiscalPeriodStatus.Closed;
        year.Status = FiscalYearStatus.Open;
        year.ClosingEntryId = null;
        year.ClosingEntry = null;
        year.ClosedAt = null;
        year.ClosedBy = null;
        Log(year, null, PeriodAction.YearReopened, nameof(FiscalYearStatus.Closed), nameof(FiscalYearStatus.Open), reason, reversal);
        await db.SaveChangesAsync();
        return year.Id;
    });
}
