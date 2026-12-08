using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;

// TASK-052 fiscal years and period closing. Finance (Admin/Owner) closes periods and years;
// only Admin locks, unlocks, reopens a period or reopens a closed year (reason required, logged).
[Authorize(Policy = "Finance")]
public class FiscalController(FiscalService service) : FactoryController
{
    public async Task<IActionResult> Index(int? yearId) => View(await service.Index(yearId));

    [HttpPost]
    public async Task<IActionResult> CreateYear()
    {
        var id = 0;
        await Feedback(async () => id = await service.CreateNextYear());
        return RedirectToAction(nameof(Index), new { yearId = id == 0 ? (int?)null : id });
    }

    [HttpPost]
    public async Task<IActionResult> Close(int id, int yearId)
    {
        await Feedback(() => service.ClosePeriod(id));
        return RedirectToAction(nameof(Index), new { yearId });
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Lock(int id, int yearId)
    {
        await Feedback(() => service.LockPeriod(id));
        return RedirectToAction(nameof(Index), new { yearId });
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reopen(PeriodReasonInput input, int yearId)
    {
        await Feedback(() => service.ReopenPeriod(input));
        return RedirectToAction(nameof(Index), new { yearId });
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Unlock(PeriodReasonInput input, int yearId)
    {
        await Feedback(() => service.UnlockPeriod(input));
        return RedirectToAction(nameof(Index), new { yearId });
    }

    public async Task<IActionResult> CloseYear(int id)
    {
        var model = await service.ClosePreview(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> CloseYear(YearCloseInput input)
    {
        if (!input.Confirm)
            ModelState.AddModelError("", "راجع قيد الإقفال ثم أكد إقفال السنة");
        else if (ModelState.IsValid && await Attempt(() => service.CloseYear(input)))
            return RedirectToAction(nameof(Index), new { yearId = input.Id });
        var model = await service.ClosePreview(input.Id);
        if (model == null) return NotFound();
        model.RequestKey = input.RequestKey;
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> ReopenYear(YearCloseInput input)
    {
        await Feedback(() => service.ReopenYear(input));
        return RedirectToAction(nameof(Index), new { yearId = input.Id });
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
