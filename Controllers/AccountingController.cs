using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;

// TASK-051 general ledger. Finance (Admin/Owner) only; the cutover is Admin only.
[Authorize(Policy = "Finance")]
public class AccountingController(AccountingService service) : FactoryController
{
    public async Task<IActionResult> Index() => View(await service.Chart());

    public async Task<IActionResult> Account(int? id, int? parentId)
    {
        AccountFormViewModel? model;
        if (id == null)
        {
            model = new AccountFormViewModel { ParentId = parentId };
            var parent = parentId == null ? null : (await service.Headers()).SingleOrDefault(x => x.Id == parentId);
            if (parent != null) { model.Type = parent.Type; model.Code = parent.Code; }
        }
        else model = await service.AccountForm(id.Value);
        if (model == null) return NotFound();
        ViewBag.Headers = await service.Headers();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Account(AccountFormViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.SaveAccount(input)))
            return RedirectToAction(nameof(Index));
        var saved = input.Id > 0 ? await service.AccountForm(input.Id) : null;
        input.IsSystem = saved?.IsSystem ?? false;
        input.HasLines = saved?.HasLines ?? false;
        ViewBag.Headers = await service.Headers();
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        await Feedback(() => service.SetAccountActive(id, active));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Settings() => View(await service.SettingsForm());

    [HttpPost]
    public async Task<IActionResult> Settings(AccountingSettingsViewModel input)
    {
        if (await Attempt(() => service.SaveSettings(input)))
            return RedirectToAction(nameof(Settings));
        return View(await service.SettingsForm(input));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Activation(DateOnly? date) => View(await service.ActivationPreview(date));

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Activation(ActivationViewModel input)
    {
        if (!input.Confirm)
            ModelState.AddModelError("", "راجع القيد الافتتاحي ثم أكد التفعيل");
        else if (ModelState.IsValid && await Attempt(() => service.Activate(input)))
            return RedirectToAction(nameof(Integrity));
        var model = await service.ActivationPreview(input.Date);
        model.RequestKey = input.RequestKey;
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate()
    {
        await Feedback(() => service.Deactivate());
        return RedirectToAction(nameof(Activation));
    }

    public async Task<IActionResult> Journal(JournalFilter filter)
    {
        ViewBag.Page = Math.Max(1, filter.Page);
        return View(await service.Journal(filter));
    }

    public async Task<IActionResult> Entry(int id)
    {
        var model = await service.Entry(id);
        return model == null ? NotFound() : View(model);
    }

    public async Task<IActionResult> Manual() => View(await service.ManualForm());

    [HttpPost]
    public async Task<IActionResult> Manual(ManualEntryViewModel input)
    {
        var id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Manual(input)))
            return RedirectToAction(nameof(Entry), new { id });
        return View(await service.ManualForm(input));
    }

    [HttpPost]
    public async Task<IActionResult> Reverse(ReverseEntryViewModel input)
    {
        var id = 0;
        if (!ModelState.IsValid || !await Attempt(async () => id = await service.ReverseManual(input)))
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            return RedirectToAction(nameof(Entry), new { id = input.Id });
        }
        return RedirectToAction(nameof(Entry), new { id });
    }

    public async Task<IActionResult> Ledger(int? accountId, DateOnly? from, DateOnly? to) => View(await service.Ledger(accountId, from, to));

    public async Task<IActionResult> Integrity() => View(await service.Integrity());

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
