using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class WorkerAdvanceService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Create(CreateAdvanceViewModel f) => posting.Idempotent(f.RequestKey, "WorkerAdvance", new
    { f.WorkerId, f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Notes }, async () =>
    {
        Rules.Require(f.Amount > 0 && await db.Set<Worker>().AnyAsync(x => x.Id == f.WorkerId && x.IsActive), "اختر عاملاً ومبلغاً موجباً");
        Rules.Amount(f.Amount);
        db.Add(new WorkerAdvance { WorkerId = f.WorkerId, Date = f.Date, Amount = f.Amount, Notes = f.Notes });
        return 0;
    });
}
