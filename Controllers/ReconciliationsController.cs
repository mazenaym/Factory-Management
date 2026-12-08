using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ReconciliationsController(BankReconciliationService service, TreasuryService treasury) : FactoryController
{
    public async Task<IActionResult> Index(int? accountId)
    {
        ViewBag.BankAccounts = await treasury.ActiveAccounts(CashAccountType.Bank);
        ViewBag.History = await service.History(accountId);
        return View(new StartReconciliationViewModel { CashAccountId = accountId ?? 0 });
    }

    [HttpPost]
    public async Task<IActionResult> Index(StartReconciliationViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Start(input)))
            return RedirectToAction(nameof(Details), new { id });
        ViewBag.BankAccounts = await treasury.ActiveAccounts(CashAccountType.Bank);
        ViewBag.History = await service.History(null);
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await service.Get(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> SetCleared(int id, int transactionId, bool cleared)
    {
        await Feedback(() => service.SetCleared(id, transactionId, cleared));
        return Redirect(Url.Action(nameof(Details), new { id }) + "#item-" + transactionId);
    }

    [HttpPost]
    public async Task<IActionResult> ClearPair(int id, int transactionId)
    {
        await Feedback(() => service.ClearPair(id, transactionId));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Finalize(int id, string? reason)
    {
        await Feedback(() => service.Finalize(id, reason));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Discard(int id)
    {
        int accountId = 0;
        if (await Attempt(async () => accountId = await service.Discard(id)))
            return RedirectToAction(nameof(Index), new { accountId });
        TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
