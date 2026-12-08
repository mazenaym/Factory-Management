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
        var query = MaterialStockQuery.Balances(db);
        if (itemId.HasValue)
            query = query.Where(x => x.ItemId == itemId);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Code.Contains(q) || x.Name.Contains(q));
        ViewBag.Page = Math.Max(1, page);
        return View(await query.OrderBy(x => x.Name).ThenBy(x => x.ItemId).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    [Authorize(Policy = "Finance")]
    public async Task<IActionResult> Availability(DateOnly date)
    {
        if (!ModelState.IsValid || date == default) return BadRequest();
        return Json(await MaterialStockQuery.Balances(db, date).Where(x => x.IsActive)
            .Select(x => new { x.ItemId, x.Quantity }).ToListAsync());
    }

    public async Task<IActionResult> Material(int id, int page = 1)
    {
        var stock = await MaterialStockQuery.Balances(db).SingleOrDefaultAsync(x => x.ItemId == id);
        if (stock == null) return NotFound();
        page = Math.Max(1, page);
        var groups = await db.Set<InventoryTransaction>().AsNoTracking().Where(x => x.Batch.ItemId == id)
            .GroupBy(x => new { x.DocumentId, x.IsReversal })
            .Select(g => new { g.Key.DocumentId, g.Key.IsReversal, Quantity = g.Sum(x => x.Quantity), Cost = g.Sum(x => x.Cost), LastId = g.Max(x => x.Id) })
            .OrderByDescending(x => x.LastId).Skip((page - 1) * 50).Take(50).ToListAsync();
        var ids = groups.Select(x => x.DocumentId).ToArray();
        var docs = await db.Documents.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var finance = User.IsInRole("Admin") || User.IsInRole("Owner");
        return View(new MaterialInventoryViewModel
        {
            Stock = stock, Page = page,
            Movements = groups.Select(x => new MaterialMovementViewModel { Document = docs[x.DocumentId], Quantity = x.Quantity, Cost = x.Cost, IsReversal = x.IsReversal }).ToList(),
            Sources = finance ? await db.Batches.AsNoTracking().Include(x => x.DocumentLine).ThenInclude(x => x.Document)
                .Where(x => x.ItemId == id && (x.DocumentLine.Document.Kind == DocumentKind.Purchase || x.DocumentLine.Document.Kind == DocumentKind.OpeningBalance))
                .OrderByDescending(x => x.Id).Take(50).ToListAsync() : []
        });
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
