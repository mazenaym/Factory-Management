using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Controllers;
public class InventoryController(ApplicationDbContext db, OpeningInventoryService openings, DocumentReadService documents, CancellationService cancellations) : FactoryController
{
    [Authorize(Policy = "Finance")]
    public async Task<IActionResult> Opening()
    {
        await OpeningChoices();
        return View(new CreateOpeningInventoryViewModel());
    }

    [HttpPost, Authorize(Policy = "Finance")]
    public async Task<IActionResult> Opening(CreateOpeningInventoryViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await openings.Create(input)))
            return RedirectToAction(nameof(OpeningDetails), new { id });
        await OpeningChoices();
        return View(input);
    }

    [Authorize(Policy = "Finance")]
    public async Task<IActionResult> OpeningDetails(int id)
    {
        var document = await documents.Details(id, DocumentKind.OpeningBalance);
        if (document == null)
            return NotFound();
        ViewBag.Batches = await documents.Batches(id);
        return View(document);
    }

    [HttpPost, Authorize(Policy = "Finance")]
    public async Task<IActionResult> ReverseOpening(int id, string reason)
    {
        if (await documents.Details(id, DocumentKind.OpeningBalance) == null)
            return NotFound();
        if (!await Attempt(() => cancellations.Cancel(id, reason)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(OpeningDetails), new { id });
    }

    private async Task OpeningChoices() => ViewBag.Items = await db.Items.AsNoTracking()
        .Where(x => x.IsActive).OrderBy(x => x.Name).ThenBy(x => x.Stage).ToListAsync();

    public async Task<IActionResult> Index(int? itemId, string? q, int page = 1)
    {
        var query = db.Batches.Include(x => x.Item).Include(x => x.DocumentLine).ThenInclude(x => x.Document).AsNoTracking().AsQueryable();
        if (itemId.HasValue)
            query = query.Where(x => x.ItemId == itemId);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Number.Contains(q) || x.Item.Name.Contains(q));
        ViewBag.Page = Math.Max(1, page);
        return View(await query.OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var b = await db.Batches.Include(x => x.Item).Include(x => x.DocumentLine).ThenInclude(x => x.Document).ThenInclude(x => x.Party).SingleOrDefaultAsync(x => x.Id == id);
        if (b == null)
            return NotFound();
        var parents = await db.Set<BatchLineage>().Include(x => x.ParentBatch).Where(x => x.ChildBatchId == id).ToListAsync();
        var children = await db.Set<BatchLineage>().Include(x => x.ChildBatch).Where(x => x.ParentBatchId == id).ToListAsync();
        var origins = await db.Set<BatchOrigin>().Include(x => x.SourceBatch).ThenInclude(x => x.DocumentLine).ThenInclude(x => x.Document).ThenInclude(x => x.Party).Where(x => x.BatchId == id).ToListAsync();
        var descendants = await db.Set<BatchOrigin>().Include(x => x.Batch).ThenInclude(x => x.Item).Where(x => x.SourceBatchId == id && x.BatchId != id).ToListAsync();
        var sales = await db.Set<SalesBatchAllocation>().Include(x => x.DocumentLine).ThenInclude(x => x.Document).Where(x => x.BatchId == id || db.Set<BatchOrigin>().Any(o => o.SourceBatchId == id && o.BatchId == x.BatchId)).ToListAsync();
        var movements = await db.Set<InventoryTransaction>().Include(x => x.Document).Where(x => x.BatchId == id).OrderBy(x => x.Id).ToListAsync();
        return View(new PlasticFactoryManagement.ViewModels.Inventory.BatchTraceabilityViewModel { Batch = b, Parents = parents, Children = children, Origins = origins, Descendants = descendants, Sales = sales, Movements = movements });
    }
}
