using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class PurchasesController(ApplicationDbContext db, PurchaseService service, DocumentReadService documents, CancellationService cancellations, ReturnReadService returns, OrderReadService orderRead) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await documents.List(DocumentKind.Purchase, from, to, q, page));
    }

    public async Task<IActionResult> Create(int? purchaseOrderId)
    {
        await Choices();
        var input = new CreatePurchaseViewModel();
        if (purchaseOrderId.HasValue) // TASK-056: prefilled from the remaining quantities of an open purchase order
        {
            try
            {
                var prefill = await orderRead.Prefill(OrderKind.PurchaseOrder, purchaseOrderId.Value);
                input.SupplierId = prefill.PartyId;
                input.DocumentDiscountAmount = prefill.DocumentDiscountAmount;
                input.Lines = prefill.Lines.Select(x => new PurchaseLineViewModel { ItemId = x.ItemId, Quantity = x.Quantity, UnitPrice = x.UnitPrice, DiscountPercent = x.DiscountPercent, DiscountAmount = x.DiscountAmount, PurchaseOrderLineId = x.OrderLineId }).ToList();
                ViewBag.OrderBanner = prefill.Banner;
            }
            catch (BusinessException e)
            {
                TempData["Error"] = e.Message;
                return RedirectToAction("Details", "PurchaseOrders", new { id = purchaseOrderId });
            }
        }
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePurchaseViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        ViewBag.OrderBanner = await orderRead.BannerForLine(OrderKind.PurchaseOrder, input.Lines.FirstOrDefault(x => x.PurchaseOrderLineId.HasValue)?.PurchaseOrderLineId);
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await documents.Details(id, DocumentKind.Purchase);
        if (document == null)
            return NotFound();
        ViewBag.Batches = await documents.Batches(id);
        ViewBag.Payments = await documents.Payments(id);
        ViewBag.Commercial = await documents.Commercial(document); // TASK-054
        ViewBag.OrderLink = await orderRead.LinkOf(id); // TASK-056
        ViewBag.Returns = await returns.ForOriginal(document); // TASK-055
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
        ViewBag.CashAccounts = await db.Set<CashAccount>().AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync(); // TASK-059: receiving / paying account
        ViewBag.Categories = await db.Set<ExpenseCategory>().OrderBy(x => x.Name).ToListAsync();
        ViewBag.Items = await db.Items.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive && x.Kind == PartyKind.Supplier).OrderBy(x => x.Name).ToListAsync();
    }
}
