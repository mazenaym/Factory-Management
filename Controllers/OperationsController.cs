using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;

[Authorize(Policy = "Finance")]
public class OperationsController(WorkbenchReadService workbench) : Controller
{
    public async Task<IActionResult> Index(int? batchId, string? q, int page = 1)
    {
        var model = await workbench.Batches(batchId, q, page);
        if (batchId.HasValue && model.Selected == null) return NotFound();
        return View(model);
    }
}
