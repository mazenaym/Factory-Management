using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class TreasuryController(ApplicationDbContext db, TreasuryService service, TreasuryReportService reports, ChequeService cheques) : FactoryController
{
    public async Task<IActionResult> Index() => View(await service.Index());

    public async Task<IActionResult> Edit(int? id, CashAccountType? type)
    {
        if (id == null) return View(new CashAccountFormViewModel { Type = type is { } t && Enum.IsDefined(t) ? t : CashAccountType.Cash });
        var a = await db.Set<CashAccount>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();
        return View(new CashAccountFormViewModel { Id = a.Id, Name = a.Name, Type = a.Type, BankName = a.BankName, AccountReference = a.AccountReference, AllowNegative = a.AllowNegative,
            ProviderName = a.ProviderName, DailyLimit = a.DailyLimit, MonthlyLimit = a.MonthlyLimit, FeePercent = a.FeePercent, FixedFee = a.FixedFee,
            IsDefault = a.IsDefault, Version = Convert.ToBase64String(a.Version), HasMovements = await db.Set<CashTransaction>().AnyAsync(x => x.CashAccountId == a.Id) });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(CashAccountFormViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Save(input)))
            return RedirectToAction(nameof(Index));
        input.HasMovements = input.Id > 0 && await db.Set<CashTransaction>().AnyAsync(x => x.CashAccountId == input.Id);
        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        await Feedback(() => service.SetActive(id, active));
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Statement(int id, DateOnly? from, DateOnly? to)
    {
        var model = await service.Statement(id, from, to);
        return model == null ? NotFound() : View(model);
    }

    public async Task<IActionResult> Opening(int? accountId)
    {
        await Accounts();
        return View(new OpeningBalanceViewModel { CashAccountId = accountId ?? 0 });
    }

    [HttpPost]
    public async Task<IActionResult> Opening(OpeningBalanceViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.AddOpening(input)))
            return RedirectToAction(nameof(Statement), new { id = input.CashAccountId, from = input.Date.ToString("yyyy-MM-dd") });
        await Accounts();
        return View(input);
    }

    public async Task<IActionResult> Transfer(int? fromAccountId)
    {
        await Accounts();
        return View(new CreateTransferViewModel { FromAccountId = fromAccountId ?? 0 });
    }

    [HttpPost]
    public async Task<IActionResult> Transfer(CreateTransferViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Transfer(input)))
            return RedirectToAction(nameof(Transfers), new { focusId = id });
        await Accounts();
        return View(input);
    }

    public async Task<IActionResult> Transfers(int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await service.Transfers(page));
    }

    [HttpPost]
    public async Task<IActionResult> CancelTransfer(int id, string reason)
    {
        await Feedback(() => service.CancelTransfer(id, reason));
        return RedirectToAction(nameof(Transfers), new { focusId = id });
    }

    // "تغيير نوع حساب": only for an account with no movements; the service refuses otherwise.
    [HttpPost]
    public async Task<IActionResult> ChangeType(int id, CashAccountType type)
    {
        await Feedback(() => service.ChangeType(id, type));
        return RedirectToAction(nameof(Index));
    }

    // حركة الخزينة: every CashTransaction with filters, totals over all matching rows and 50-row pages.
    public async Task<IActionResult> Movements(MovementFilter filter) => View(await reports.Movements(filter));

    // محفظة الشيكات.
    public async Task<IActionResult> Cheques(ChequeFilter filter) => View(await cheques.Portfolio(filter, service));

    public async Task<IActionResult> Daily(DateOnly? date) => View(await service.Daily(date ?? BusinessClock.Today));

    private async Task Accounts() => ViewBag.CashAccounts = await service.ActiveAccounts();

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
