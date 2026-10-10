using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ExpenseCategoriesController(ApplicationDbContext db, ExpenseCategoryService service) : FactoryController
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await db.Set<ExpenseCategory>().Where(x => q == null || x.Name.Contains(q)).OrderBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    public async Task<IActionResult> Edit(int id = 0)
    {
        var input = new EditExpenseCategoryViewModel();
        if (id != 0)
        {
            var entity = await db.Set<ExpenseCategory>().SingleOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return NotFound();
            input = new EditExpenseCategoryViewModel
            {
                Id = entity.Id,
                Name = entity.Name
            };
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditExpenseCategoryViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Save(input)))
            return RedirectToAction(nameof(Index));
        return View(input);
    }
}
