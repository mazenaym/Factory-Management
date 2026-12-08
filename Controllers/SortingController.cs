using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class SortingController(ApplicationDbContext db, SortingService service, DocumentReadService documents, CancellationService cancellations) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await documents.List(DocumentKind.Sorting, from, to, q, page));
    }

    public async Task<IActionResult> Create(int? itemId, int? batchId, int? stageId)
    {
        await Choices();
        var input = new CreateSortingViewModel();
        // Old bookmarked source links resolve to the material's entire available balance.
        if (!itemId.HasValue && batchId.HasValue)
        {
            itemId = await db.Batches.Where(x => x.Id == batchId).Select(x => (int?)x.ItemId).SingleOrDefaultAsync();
            if (!itemId.HasValue) return NotFound();
        }
        if (itemId.HasValue)
        {
            var stock = await MaterialStockQuery.Balances(db, input.Date).SingleOrDefaultAsync(x => x.ItemId == itemId && x.IsActive);
            if (stock == null) return NotFound();
            input.Inputs = [new() { ItemId = stock.ItemId, Quantity = stock.Quantity }];
        }
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSortingViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await documents.Details(id, DocumentKind.Sorting);
        if (document == null)
            return NotFound();
        ViewBag.Batches = await documents.Batches(id);
        ViewBag.CostBreakdown = new TransformationCostViewModel { Document = document, Outputs = (List<InventoryBatch>)ViewBag.Batches };
        ViewBag.Payments = await documents.Payments(id);
        return View(document);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        if (await documents.Details(id, DocumentKind.Sorting) == null)
            return NotFound();
        if (!await Attempt(() => cancellations.Cancel(id, reason)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task Choices()
    {
        ViewBag.Items = await db.Items.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Stock = await MaterialStockQuery.Balances(db).Where(x => x.IsActive).OrderBy(x => x.Name).ThenBy(x => x.ItemId).ToListAsync();
    }
}
