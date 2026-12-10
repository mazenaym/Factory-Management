using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Returns;

namespace PlasticFactoryManagement.Controllers;
// TASK-055 purchase returns. Admin/Owner only: values, costs and refunds are finance data; Employee has no access.
[Authorize(Policy = "Finance")]
public class PurchaseReturnsController(PurchaseReturnService service, ReturnReadService read) : FactoryController
{
    private const DocumentKind Kind = DocumentKind.PurchaseReturn;

    public async Task<IActionResult> Index(string? q, DateOnly? from, DateOnly? to, int page = 1)
    {
        var (rows, hasNext) = await read.List(Kind, q, from, to, page);
        ViewBag.Page = Math.Max(1, page);
        ViewBag.HasNext = hasNext;
        return View(rows);
    }

    public async Task<IActionResult> Create(int originalId)
    {
        var form = await read.Form(originalId, DocumentKind.Purchase);
        return form == null ? NotFound() : View(form);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateReturnViewModel input)
    {
        var id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return RedirectToAction(nameof(Details), new { id });
        var form = await read.Form(input.OriginalDocumentId, DocumentKind.Purchase, input);
        return form == null ? NotFound() : View(form);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await read.Details(id, Kind);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason, string? version)
    {
        if (await read.Details(id, Kind) == null) return NotFound();
        if (!await Attempt(() => service.Cancel(id, reason, version)))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Report(DateOnly? from, DateOnly? to, int? partyId, int? itemId, ReturnReason? reason, int page = 1)
    {
        try
        {
            var model = await read.Report(Kind, from, to, partyId, itemId, reason, page);
            ViewBag.Page = model.Page;
            ViewBag.HasNext = model.HasNext;
            return View(model);
        }
        catch (BusinessException e)
        {
            TempData["Error"] = e.Message;
            return RedirectToAction(nameof(Report));
        }
    }
}
