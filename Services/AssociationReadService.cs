using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

public class AssociationReadService(ApplicationDbContext db)
{
    public async Task<AssociationOverviewViewModel> Overview(DateOnly month, DateOnly today, int page = 1, string? q = null, int? focusId = null)
    {
        var first = new DateOnly(month.Year, month.Month, 1);
        var nextMonth = first.AddMonths(1);
        var installments = db.Set<AssociationInstallment>().AsNoTracking();
        var outstanding = installments.Where(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount) < x.Amount);
        var overdue = await outstanding.Where(x => x.DueDate < today).Select(x => new { x.Amount, Paid = x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount) }).ToListAsync();
        var associations = db.Set<SavingAssociation>().AsNoTracking().Where(x => q == null || x.Name.Contains(q));
        var model = new AssociationOverviewViewModel
        {
            Month = first, Today = today, Page = Math.Max(1, page), Query = q, FocusId = focusId,
            TotalAssociations = await associations.CountAsync(),
            MonthInstallments = await installments.AsSplitQuery().Include(x => x.SavingAssociation).Include(x => x.Payments).Where(x => x.DueDate >= first && x.DueDate < nextMonth).OrderBy(x => x.DueDate).ThenBy(x => x.SavingAssociation.Name).ToListAsync(),
            OverdueAmount = overdue.Sum(x => x.Amount - x.Paid),
            NextDue = await outstanding.AsSplitQuery().Include(x => x.SavingAssociation).Include(x => x.Payments).Where(x => x.DueDate >= today).OrderBy(x => x.DueDate).ThenBy(x => x.Id).FirstOrDefaultAsync(),
            Associations = await associations.AsSplitQuery().Include(x => x.Installments).ThenInclude(x => x.Payments).OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 12).Take(12).ToListAsync()
        };
        if (focusId.HasValue && !model.Associations.Any(x => x.Id == focusId))
        {
            var focused = await db.Set<SavingAssociation>().AsNoTracking().AsSplitQuery().Include(x => x.Installments).ThenInclude(x => x.Payments).SingleOrDefaultAsync(x => x.Id == focusId);
            if (focused != null) model.Associations.Insert(0, focused);
        }
        return model;
    }
}

