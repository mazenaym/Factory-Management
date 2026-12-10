using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class SalesController(ApplicationDbContext db, SalesService service, SalesTraceabilityService trace, DocumentReadService documents, CancellationService cancellations, ReturnReadService returns, OrderReadService orderRead) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, string? q, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await documents.List(DocumentKind.Sale, from, to, q, page));
    }

    public async Task<IActionResult> Create(int? itemId, int? salesOrderId)
    {
        await Choices();
        var input = new CreateSaleViewModel();
        if (salesOrderId.HasValue) // TASK-056: prefilled from the remaining quantities of an open sales order
        {
            try
            {
                var prefill = await orderRead.Prefill(OrderKind.SalesOrder, salesOrderId.Value);
                input.CustomerId = prefill.PartyId;
                input.DocumentDiscountAmount = prefill.DocumentDiscountAmount;
                input.Lines = prefill.Lines.Select(x => new SaleLineViewModel { ItemId = x.ItemId, Quantity = x.Quantity, UnitPrice = x.UnitPrice, DiscountPercent = x.DiscountPercent, DiscountAmount = x.DiscountAmount, SalesOrderLineId = x.OrderLineId }).ToList();
                ViewBag.OrderBanner = prefill.Banner;
            }
            catch (BusinessException e)
            {
                TempData["Error"] = e.Message;
                return RedirectToAction("Details", "SalesOrders", new { id = salesOrderId });
            }
        }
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
        ViewBag.OrderBanner = await orderRead.BannerForLine(OrderKind.SalesOrder, input.Lines.FirstOrDefault(x => x.SalesOrderLineId.HasValue)?.SalesOrderLineId);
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
        ViewBag.Commercial = await documents.Commercial(document); // TASK-054
        ViewBag.OrderLink = await orderRead.LinkOf(id); // TASK-056
        var saleReturns = await returns.ForOriginal(document); // TASK-055
        ViewBag.Returns = saleReturns;
        var live = saleReturns.Returns.Where(x => x.Status == DocumentStatus.Finalized).ToList();
        ViewBag.CostSummary = new SaleCostSummaryViewModel
        {
            Revenue = document.Total,
            CostOfGoodsSold = document.Lines.SelectMany(x => x.Allocations).Sum(x => x.Cost),
            ReturnedRevenue = live.Sum(x => x.Total),
            ReturnedCost = live.Sum(x => x.Cost)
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
        ViewBag.CashAccounts = await db.Set<CashAccount>().AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync(); // TASK-059: receiving / paying account
        ViewBag.Items = await db.Items.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive && x.Kind == PartyKind.Customer).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Stock = await MaterialStockQuery.Balances(db).Where(x => x.IsActive).OrderBy(x => x.Name).ThenBy(x => x.ItemId).ToListAsync();
    }
}
