using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Controllers;
// TASK-053 stock take. Admin/Owner only: count screens show batch unit costs and posting changes stock and the ledger.
[Authorize(Policy = "Finance")]
public class StockCountsController(ApplicationDbContext db, StockCountService service) : FactoryController
{
    public async Task<IActionResult> Index(StockCountStatus? status, int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        ViewBag.Status = status;
        return View(await service.List(status, page));
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return View(new CreateStockCountViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateStockCountViewModel input)
    {
        var id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Details(int id, string? q, int page = 1)
    {
        var model = await service.Details(id, q, page);
        if (model == null) return NotFound();
        ViewBag.Page = model.Page;
        ViewBag.HasNext = model.HasNext;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Save(SaveStockCountViewModel input, string? q, int page = 1)
    {
        if (!ModelState.IsValid)
            TempData["Error"] = "تحقق من الكميات المدخلة (صفر أو أكثر، ثلاث منازل عشرية كحد أقصى).";
        else if (!await Attempt(() => service.Save(input)))
            TempData["Error"] = Errors();
        return RedirectToAction(nameof(Details), new { id = input.Id, q, page });
    }

    [HttpPost]
    public async Task<IActionResult> Recount(int id, int? lineId, string? q, int page = 1)
    {
        if (!await Attempt(() => service.Recount(id, lineId)))
            TempData["Error"] = Errors();
        return RedirectToAction(nameof(Details), new { id, q, page });
    }

    [HttpPost]
    public async Task<IActionResult> Post(PostStockCountViewModel input)
    {
        if (!ModelState.IsValid || !await Attempt(() => service.Post(input)))
            TempData["Error"] = Errors();
        return RedirectToAction(nameof(Details), new { id = input.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        if (!await Attempt(() => service.Cancel(id, reason)))
            TempData["Error"] = Errors();
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Variance(DateOnly? from, DateOnly? to, int? itemId, int page = 1)
    {
        try
        {
            var model = await service.Variance(from, to, itemId, page);
            ViewBag.Page = model.Page;
            ViewBag.HasNext = model.HasNext;
            return View(model);
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
            return RedirectToAction(nameof(Variance));
        }
    }

    private string Errors() => string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));

    private async Task Choices() => ViewBag.Items = await db.Items.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();
}
