using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class PurchasesController(ApplicationDbContext db, PurchaseService service, DocumentReadService documents, CancellationService cancellations) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await documents.List(DocumentKind.Purchase, from, to, q, page));
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return View(new CreatePurchaseViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePurchaseViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await documents.Details(id, DocumentKind.Purchase);
        if (document == null)
            return NotFound();
        ViewBag.Batches = await documents.Batches(id);
        ViewBag.Payments = await documents.Payments(id);
        ViewBag.Expenses = await db.Set<Expense>().AsNoTracking().Include(x => x.ExpenseCategory)
            .Where(x => x.PurchaseDocumentId == id).OrderBy(x => x.Id).ToListAsync();
        return View(document);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        if (await documents.Details(id, DocumentKind.Purchase) == null)
            return NotFound();
        if (!await Attempt(() => cancellations.Cancel(id, reason)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task Choices()
    {
        ViewBag.Categories = await db.Set<ExpenseCategory>().OrderBy(x => x.Name).ToListAsync();
        ViewBag.Items = await db.Items.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive && x.Kind == PartyKind.Supplier).OrderBy(x => x.Name).ToListAsync();
    }
}
