using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
// TASK-054 price lists. Admin/Owner only: purchase prices are cost data and never shown to Employee.
[Authorize(Policy = "Finance")]
public class PriceListsController(ApplicationDbContext db, PriceListService service, CommercialService commercial) : FactoryController
{
    public async Task<IActionResult> Index(int page = 1)
    {
        page = Math.Max(1, page);
        ViewBag.Page = page;
        ViewBag.Counts = await db.Set<PriceListItem>().Where(x => x.IsActive).GroupBy(x => x.PriceListId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        return View(await db.Set<PriceList>().AsNoTracking().OrderBy(x => x.Kind).ThenByDescending(x => x.IsDefault).ThenBy(x => x.Name).Skip((page - 1) * 50).Take(50).ToListAsync());
    }

    public async Task<IActionResult> Edit(int id = 0, PriceListKind kind = PriceListKind.Sales)
    {
        var model = new EditPriceListViewModel { Kind = kind };
        if (id != 0)
        {
            var list = await db.Set<PriceList>().AsNoTracking().Include(x => x.Items.Where(i => i.IsActive)).SingleOrDefaultAsync(x => x.Id == id);
            if (list == null) return NotFound();
            model = new EditPriceListViewModel
            {
                Id = list.Id, OriginalRowVersion = Convert.ToBase64String(list.Version), Name = list.Name, Kind = list.Kind, IsActive = list.IsActive, IsDefault = list.IsDefault,
                ValidFrom = list.ValidFrom, ValidTo = list.ValidTo,
                Rows = list.Items.OrderBy(x => x.ItemId).ThenBy(x => x.MinQuantityKg).Select(x => new PriceListRowViewModel { Id = x.Id, ItemId = x.ItemId, PricePerKg = x.PricePerKg, MinQuantityKg = x.MinQuantityKg }).ToList()
            };
        }
        await Choices();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditPriceListViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Save(input)))
            return RedirectToAction(nameof(Edit), new { id });
        await Choices();
        return View(input);
    }

    // Small JSON endpoint used by the sale / purchase forms to prefill the unit price. The server re-resolves at posting.
    public async Task<IActionResult> Quote(PriceListKind kind, int? partyId, int itemId, decimal quantity, DateOnly? date)
    {
        var quote = await commercial.PriceFor(kind, partyId, itemId, Math.Max(0, quantity), date ?? BusinessClock.Today);
        return Json(quote == null ? new { found = false, price = 0m, priceListItemId = (int?)null, list = "" }
            : new { found = true, price = quote.PricePerKg, priceListItemId = (int?)quote.PriceListItemId, list = quote.ListName });
    }

    public async Task<IActionResult> Variance(DateOnly? from, DateOnly? to, PriceListKind? kind, bool onlyDifferent = true, int page = 1)
    {
        page = Math.Max(1, page);
        var end = to ?? BusinessClock.Today;
        var start = from ?? end.AddDays(-30);
        ViewBag.From = start; ViewBag.To = end; ViewBag.Kind = kind; ViewBag.OnlyDifferent = onlyDifferent; ViewBag.Page = page;
        var query = service.Variance(start, end, kind, onlyDifferent);
        var rows = await query.Skip((page - 1) * 50).Take(51).ToListAsync();
        ViewBag.HasNext = rows.Count > 50;
        ViewBag.Total = (await query.Select(x => new { x.UnitPrice, x.ListUnitPrice, x.Quantity }).ToListAsync()).Sum(x => Math.Round((x.UnitPrice - x.ListUnitPrice) * x.Quantity, 2, MidpointRounding.AwayFromZero));
        return View(rows.Take(50).ToList());
    }

    private async Task Choices() => ViewBag.Items = await db.Items.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
}
