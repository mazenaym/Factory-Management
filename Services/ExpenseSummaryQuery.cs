using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

public static class ExpenseSummaryQuery
{
    public static Task<List<ExpenseCategoryTotalViewModel>> Categories(ApplicationDbContext db, DateOnly from, DateOnly to, int? categoryId = null, string? q = null)
    {
        var originals = db.Set<Expense>().AsNoTracking().Where(x => x.Date >= from && x.Date <= to
            && (!categoryId.HasValue || x.ExpenseCategoryId == categoryId) && (q == null || x.Description.Contains(q)))
            .Select(x => new { CategoryId = x.ExpenseCategoryId, x.ExpenseCategory.Name, x.Amount });
        var corrections = db.Set<FinancialCorrection>().AsNoTracking().Where(x => x.ExpenseId != null && x.Date >= from && x.Date <= to
            && (!categoryId.HasValue || x.Expense!.ExpenseCategoryId == categoryId) && (q == null || x.Expense!.Description.Contains(q)))
            .Select(x => new { CategoryId = x.Expense!.ExpenseCategoryId, x.Expense.ExpenseCategory.Name, x.Amount });
        return originals.Concat(corrections).GroupBy(x => new { x.CategoryId, x.Name })
            .Select(g => new ExpenseCategoryTotalViewModel { CategoryId = g.Key.CategoryId, Name = g.Key.Name, Amount = g.Sum(x => x.Amount) })
            .OrderBy(x => x.Name).ToListAsync();
    }
}
