using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class WorkerAdvanceService(ApplicationDbContext db, PostingService posting, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateAdvanceViewModel f) => posting.Idempotent(f.RequestKey, "WorkerAdvance", f.ApplyFee
    ? new { Advance = (f.PaidFromAccountId == null ? (object)new { f.WorkerId, f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Notes } : new { f.WorkerId, f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Notes, f.PaidFromAccountId }), f.ApplyFee }
    : f.PaidFromAccountId == null
    ? new { f.WorkerId, f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Notes }
    : (object)new { f.WorkerId, f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Notes, f.PaidFromAccountId }, async () =>
    {
        Rules.Require(f.Amount > 0 && await db.Set<Worker>().AnyAsync(x => x.Id == f.WorkerId && x.IsActive), "اختر عاملاً ومبلغاً موجباً");
        Rules.Amount(f.Amount);
        await periods.Require(f.Date); // TASK-052
        var account = await treasury.ResolveAny(f.PaidFromAccountId);
        var advance = new WorkerAdvance { WorkerId = f.WorkerId, Date = f.Date, Amount = f.Amount, Notes = f.Notes, PaidFromAccountId = account.Id };
        db.Add(advance);
        var worker = await db.Set<Worker>().Where(x => x.Id == f.WorkerId).Select(x => x.Name).SingleAsync();
        var movement = treasury.Post(account, new CashTransaction { Date = f.Date, Amount = -f.Amount, Kind = CashTransactionKind.AdvancePayment, WorkerAdvance = advance, Description = "سلفة " + worker });
        await journal.PostAdvance(advance, worker);
        await treasury.ApplyFee(account, movement, f.ApplyFee); // TASK-059
        return 0;
    });
}
