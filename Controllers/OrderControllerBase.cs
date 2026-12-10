using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
// TASK-056 quotations / sales orders / purchase orders. Admin/Owner only: prices, totals and customers are finance data; Employee has no access.
// The three screens share the views in Views/Orders; the status machine is enforced by OrderService, never by the form.
[Authorize(Policy = "Finance")]
public abstract class OrderControllerBase(OrderService service, OrderReadService read, ApplicationDbContext db) : FactoryController
{
    protected abstract OrderKind Kind { get; }
    private IActionResult Page(string name, object model) { ViewBag.Kind = Kind; return View($"~/Views/Orders/{name}.cshtml", model); }

    public async Task<IActionResult> Index(OrderStatus? status, string? q, DateOnly? from, DateOnly? to, string? view, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        var model = await read.List(Kind, status, q, from, to, view, page);
        ViewBag.HasNext = model.HasNext;
        return Page("Index", model);
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return Page("Form", new OrderFormViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(OrderFormViewModel input)
    {
        int id = 0;
        input.Id = null;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Save(Kind, input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return Page("Form", input);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var form = await read.Form(Kind, id);
        if (form == null) return NotFound();
        await Choices();
        return Page("Form", form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, OrderFormViewModel input)
    {
        input.Id = id;
        if (ModelState.IsValid && await Attempt(() => service.Save(Kind, input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return Page("Form", input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await read.Details(Kind, id);
        return model == null ? NotFound() : Page("Details", model);
    }

    [HttpPost]
    public async Task<IActionResult> Act(int id, OrderAction action, string? version, string? reason)
    {
        if (await read.Details(Kind, id) == null) return NotFound();
        if (!await Attempt(() => service.Act(Kind, id, action, version, reason)))
            Fail();
        return RedirectToAction(nameof(Details), new { id });
    }

    // Edits of a confirmed order: quantity down to >= fulfilled, price on unfulfilled lines, expected date; always with a reason.
    [HttpPost]
    public async Task<IActionResult> Amend(int id, AmendOrderViewModel input)
    {
        if (await read.Details(Kind, id) == null) return NotFound();
        if (!ModelState.IsValid || !await Attempt(() => service.Amend(Kind, id, input)))
            Fail();
        return RedirectToAction(nameof(Details), new { id });
    }

    protected void Fail() => TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));

    private async Task Choices()
    {
        var supplier = Kind == OrderKind.PurchaseOrder;
        ViewBag.Items = await db.Items.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive && x.Kind == (supplier ? PartyKind.Supplier : PartyKind.Customer)).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Terms = await db.Set<PaymentTerm>().Where(x => x.IsActive).OrderBy(x => x.DaysNet).ToListAsync();
        var listKind = supplier ? PriceListKind.Purchase : PriceListKind.Sales;
        ViewBag.Lists = await db.Set<PriceList>().Where(x => x.IsActive && x.Kind == listKind).OrderBy(x => x.Name).ToListAsync();
    }
}

[Authorize(Policy = "Finance")]
public class QuotationsController(OrderService service, OrderReadService read, ApplicationDbContext db) : OrderControllerBase(service, read, db)
{
    private readonly OrderService orders = service;
    protected override OrderKind Kind => OrderKind.Quotation;

    [HttpPost]
    public async Task<IActionResult> Convert(int id, string? version, Guid requestKey)
    {
        int orderId = 0;
        if (await Attempt(async () => orderId = await orders.ConvertQuotation(id, requestKey, version)))
            return RedirectToAction("Details", "SalesOrders", new { id = orderId });
        Fail();
        return RedirectToAction(nameof(Details), new { id });
    }
}

[Authorize(Policy = "Finance")]
public class SalesOrdersController(OrderService service, OrderReadService read, ApplicationDbContext db) : OrderControllerBase(service, read, db)
{
    private readonly OrderService orders = service;
    private readonly OrderReadService reads = read;
    protected override OrderKind Kind => OrderKind.SalesOrder;

    // "العجز عن تلبية الأوامر": open sales orders vs stock.
    public async Task<IActionResult> Shortfall() => View("~/Views/Orders/Shortfall.cshtml", await reads.Shortfall());

    public async Task<IActionResult> Settings() => View("~/Views/Orders/Settings.cshtml", (await orders.Settings()).OverDeliveryTolerancePercent);

    [HttpPost]
    public async Task<IActionResult> Settings(decimal tolerance)
    {
        if (await Attempt(() => orders.SaveTolerance(tolerance)))
            return RedirectToAction(nameof(Settings));
        return View("~/Views/Orders/Settings.cshtml", tolerance);
    }
}

[Authorize(Policy = "Finance")]
public class PurchaseOrdersController(OrderService service, OrderReadService read, ApplicationDbContext db) : OrderControllerBase(service, read, db)
{
    protected override OrderKind Kind => OrderKind.PurchaseOrder;
}
