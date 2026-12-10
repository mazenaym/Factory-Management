using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Controllers;
// TASK-053 manual inventory adjustments and the shrinkage report. Admin/Owner only (values at batch cost).
[Authorize(Policy = "Finance")]
public class InventoryAdjustmentsController(ApplicationDbContext db, InventoryAdjustmentService service) : FactoryController
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var (rows, hasNext) = await service.List(q, page);
        ViewBag.Page = Math.Max(1, page);
        ViewBag.HasNext = hasNext;
        return View(rows);
    }

    public async Task<IActionResult> Create(int? itemId, int? batchId)
    {
        var input = new CreateInventoryAdjustmentViewModel();
        if (batchId is { } b)
        {
            input.BatchId = b;
            itemId ??= await db.Batches.Where(x => x.Id == b).Select(x => (int?)x.ItemId).SingleOrDefaultAsync();
        }
        await Choices(itemId);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateInventoryAdjustmentViewModel input, int? itemId)
    {
        var id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        itemId ??= await db.Batches.Where(x => x.Id == input.BatchId).Select(x => (int?)x.ItemId).SingleOrDefaultAsync();
        await Choices(itemId);
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var row = await service.Details(id);
        return row == null ? NotFound() : View(row);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        if (!await Attempt(() => service.Cancel(id, reason)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Details), new { id });
    }

    // Movement / journal links point at the MaterialDocument id: open the count or adjustment that owns it.
    public async Task<IActionResult> Document(int id)
    {
        var count = await db.Set<StockCount>().Where(x => x.DocumentId == id).Select(x => (int?)x.Id).SingleOrDefaultAsync();
        if (count != null) return RedirectToAction("Details", "StockCounts", new { id = count });
        var adjustment = await db.Set<InventoryAdjustment>().Where(x => x.DocumentId == id).Select(x => (int?)x.Id).SingleOrDefaultAsync();
        return adjustment == null ? NotFound() : RedirectToAction(nameof(Details), new { id = adjustment });
    }

    public async Task<IActionResult> Shrinkage(DateOnly? from, DateOnly? to, AdjustmentReason? reason, int page = 1)
    {
        try
        {
            var model = await service.Shrinkage(from, to, reason, page);
            ViewBag.Page = model.Page;
            ViewBag.HasNext = model.HasNext;
            return View(model);
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
            return RedirectToAction(nameof(Shrinkage));
        }
    }

    private async Task Choices(int? itemId)
    {
        ViewBag.Items = await db.Items.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();
        ViewBag.ItemId = itemId;
        ViewBag.Batches = itemId == null ? new List<InventoryBatch>() : await db.Batches.AsNoTracking().Where(x => x.ItemId == itemId)
            .OrderByDescending(x => x.AvailableKg > 0).ThenBy(x => x.Date).ThenBy(x => x.Id).Take(200).ToListAsync();
    }
}
