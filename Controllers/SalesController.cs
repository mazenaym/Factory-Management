using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class SalesController(ApplicationDbContext db, SalesService service, SalesTraceabilityService trace, DocumentReadService documents, CancellationService cancellations) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await documents.List(DocumentKind.Sale, from, to, q, page));
    }

    public async Task<IActionResult> Create(int? itemId)
    {
        await Choices();
        var input = new CreateSaleViewModel();
        if (itemId.HasValue && await db.Items.AnyAsync(x => x.Id == itemId && x.IsActive)) input.Lines[0].ItemId = itemId.Value;
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSaleViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await documents.Details(id, DocumentKind.Sale);
        if (document == null)
            return NotFound();
        ViewBag.Batches = await documents.Batches(id);
        ViewBag.Payments = await documents.Payments(id);
        ViewBag.Sources = await trace.Sources(id);
        ViewBag.CostSummary = new SaleCostSummaryViewModel
        {
            Revenue = document.Total,
            CostOfGoodsSold = document.Lines.SelectMany(x => x.Allocations).Sum(x => x.Cost)
        };
        return View(document);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        if (await documents.Details(id, DocumentKind.Sale) == null)
            return NotFound();
        if (!await Attempt(() => cancellations.Cancel(id, reason)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task Choices()
    {
        ViewBag.Items = await db.Items.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive && x.Kind == PartyKind.Customer).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Batches = await db.Batches.Include(x => x.Item).Where(x => x.AvailableKg > 0).OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
    }
}
