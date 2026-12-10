using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class WorkerService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Save(EditWorkerViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name), "الاسم مطلوب");
        Rules.Amount(f.WeeklyWage);
        Rules.Amount(f.OvertimeRate);
        var w = f.Id == 0 ? new Worker() : await db.Set<Worker>().SingleOrDefaultAsync(x => x.Id == f.Id)
            ?? throw new BusinessException("العامل غير موجود. افتح أحدث نسخة من السجل.");
        if (f.Id == 0)
            db.Add(w);
        else
            RowVersionGuard.Apply(db, w, f.OriginalRowVersion);
        w.Name = f.Name;
        w.Phone = f.Phone;
        w.JobTitle = (f.JobTitle ?? "").Trim();
        w.Shift = (f.Shift ?? "").Trim();
        w.WeeklyWage = f.WeeklyWage;
        w.OvertimeRate = f.OvertimeRate;
        w.StartDate = f.StartDate;
        w.IsActive = f.IsActive;
        w.Notes = f.Notes;
        await db.SaveChangesAsync();
        return w.Id;
    });
}
