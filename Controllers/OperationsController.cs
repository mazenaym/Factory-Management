using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace PlasticFactoryManagement.Controllers;

[Authorize(Policy = "Finance")]
public class OperationsController(WorkbenchReadService workbench, ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? itemId, int? batchId, string? q, int page = 1)
    {
        if (!itemId.HasValue && batchId.HasValue)
        {
            itemId = await db.Batches.Where(x => x.Id == batchId).Select(x => (int?)x.ItemId).SingleOrDefaultAsync();
            if (!itemId.HasValue) return NotFound();
        }
        var model = await workbench.Materials(itemId, q, page);
        if (itemId.HasValue && model.Selected == null) return NotFound();
        return View(model);
    }
}
