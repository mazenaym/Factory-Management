using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ProductionStagesController(ApplicationDbContext db, ProductionStageService service) : FactoryController
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await db.Set<ProductionStage>().Where(x => q == null || x.Name.Contains(q)).OrderBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    public async Task<IActionResult> Edit(int id = 0)
    {
        var input = new EditProductionStageViewModel();
        if (id != 0)
        {
            var entity = await db.Set<ProductionStage>().SingleOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return NotFound();
            input = new EditProductionStageViewModel
            {
                Id = entity.Id,
                Name = entity.Name,
                IsActive = entity.IsActive
            };
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditProductionStageViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Save(input)))
            return RedirectToAction(nameof(Index));
        return View(input);
    }
}
