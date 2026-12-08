using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// TASK-052: the single check that a business date may receive postings.
// Enforced once accounting is activated (the cutover seeds its fiscal year): the date must belong to an Open period
// of a fiscal year. Dates before the cutover are checked at the cutover date, because opening-type events are posted
// there and every other back-dated operation is rejected by JournalPostingService.
// Always called inside the caller's PostingService transaction (after sp_getapplock "FactoryPosting"), so a period
// cannot close between the check and the commit of the posting.
public class PeriodGuard(ApplicationDbContext db)
{
    // Upgrade tests run current services against databases migrated to an older schema: no fiscal tables = not enforced.
    private async Task<DateOnly?> ActivatedOn() => (await db.Database.SqlQueryRaw<DateOnly?>(
        "IF OBJECT_ID(N'[dbo].[FiscalPeriod]', N'U') IS NULL OR OBJECT_ID(N'[dbo].[AccountingSettings]', N'U') IS NULL SELECT CAST(NULL AS date) AS [Value] ELSE SELECT [ActivatedOn] AS [Value] FROM [dbo].[AccountingSettings]")
        .ToListAsync()).SingleOrDefault();

    public async Task<bool> Enforced() => await ActivatedOn() != null;

    private async Task<FiscalPeriod?> PeriodOf(DateOnly date) => await db.Set<FiscalPeriod>().AsNoTracking().Include(x => x.FiscalYear)
        .SingleOrDefaultAsync(x => x.StartDate <= date && x.EndDate >= date);

    // Throws an Arabic BusinessException when the date belongs to a Closed/Locked period or to no fiscal year.
    public async Task Require(DateOnly date)
    {
        if (await ActivatedOn() is not { } activated) return;
        var effective = date < activated ? activated : date;
        var period = await PeriodOf(effective);
        Rules.Require(period != null,
            $"لا توجد سنة مالية تشمل تاريخ {effective:yyyy/MM/dd}. أنشئ السنة المالية من شاشة «السنوات والفترات المالية» ثم أعد المحاولة.");
        Rules.Require(period!.Status == FiscalPeriodStatus.Open,
            $"الفترة المالية {period.Name} {Labels.Fiscal(period.Status)}؛ لا يمكن التسجيل بتاريخ {effective:yyyy/MM/dd}. سجل العملية بتاريخ داخل فترة مفتوحة أو اطلب من المدير إعادة فتح الفترة.");
    }

    // For cancellations, reversals and corrections: the ORIGINAL record must sit in an open period, because its
    // reversal would change a closed period's figures. Otherwise the user posts a correction in the current open period.
    public async Task RequireOriginal(DateOnly originalDate, string what)
    {
        if (await ActivatedOn() is not { } activated) return;
        var effective = originalDate < activated ? activated : originalDate;
        var period = await PeriodOf(effective);
        if (period == null || period.Status == FiscalPeriodStatus.Open) return;
        throw new BusinessException(
            $"{what} بتاريخ {originalDate:yyyy/MM/dd} يقع في الفترة المالية {period.Name} وهي {Labels.Fiscal(period.Status)}؛ لا يمكن إلغاؤه أو عكسه. " +
            "سجل عملية تصحيح (مرتجع/قيد تسوية/مصروف أو تحصيل معاكس) بتاريخ داخل الفترة المفتوحة الحالية.");
    }
}
