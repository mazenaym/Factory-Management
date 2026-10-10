using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ExpenseCategoryService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Save(EditExpenseCategoryViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name), "الاسم مطلوب");
        var c = f.Id == 0 ? new ExpenseCategory() : await db.Set<ExpenseCategory>().SingleAsync(x => x.Id == f.Id);
        if (f.Id == 0)
            db.Add(c);
        c.Name = f.Name;
        await db.SaveChangesAsync();
        return c.Id;
    });
}
