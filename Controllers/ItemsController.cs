using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ItemsController(ApplicationDbContext db, ItemService service) : FactoryController
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await db.Set<Item>().Where(x => q == null || x.Name.Contains(q)).OrderBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    public async Task<IActionResult> Edit(int id = 0)
    {
        var input = new EditItemViewModel();
        if (id != 0)
        {
            var entity = await db.Set<Item>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return NotFound();
            var level = await db.Set<ItemStockLevel>().AsNoTracking().SingleOrDefaultAsync(x => x.ItemId == id);
            input = new EditItemViewModel
            {
                Id = entity.Id,
                OriginalRowVersion = Convert.ToBase64String(entity.Version),
                Name = entity.Name,
                Code = entity.Code,
                Category = entity.Category,
                Stage = entity.Stage,
                IsActive = entity.IsActive,
                Notes = entity.Notes,
                MinStockKg = level?.MinStockKg,
                ReorderKg = level?.ReorderKg
            };
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditItemViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Save(input)))
            return RedirectToAction(nameof(Index));
        return View(input);
    }
}
