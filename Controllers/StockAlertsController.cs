using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Controllers;
// TASK-053 low-stock list ("نواقص المخزون"). Every signed-in user may read quantities; last purchase price and supplier
// are loaded only for Admin/Owner. Editing thresholds is Admin/Owner only.
public class StockAlertsController(StockAlertService service) : FactoryController
{
    private bool Finance => User.IsInRole("Admin") || User.IsInRole("Owner");

    public async Task<IActionResult> Index(string? q, MaterialStage? stage, string? category, int page = 1)
    {
        var model = await service.LowStock(q, stage, category, page, Finance);
        ViewBag.Page = model.Page;
        ViewBag.HasNext = model.HasNext;
        return View(model);
    }

    [Authorize(Policy = "Finance")]
    public async Task<IActionResult> Thresholds(string? q, int page = 1)
    {
        var model = await service.Grid(q, page);
        ViewBag.Page = model.Page;
        ViewBag.HasNext = model.HasNext;
        return View(model);
    }

    [HttpPost, Authorize(Policy = "Finance")]
    public async Task<IActionResult> Thresholds(List<ThresholdRowInput> rows, string? q, int page = 1)
    {
        if (!ModelState.IsValid)
            TempData["Error"] = "تحقق من القيم: أرقام صفر أو أكثر بثلاث منازل عشرية كحد أقصى.";
        else if (!await Attempt(() => service.SaveThresholds(rows)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Thresholds), new { q, page });
    }
}
