using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ChequesController(ApplicationDbContext db, ChequeService service, ReportService reports, TreasuryService treasury) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1, int? focusId = null)
    {
        var rows = await db.Set<Cheque>().Include(x => x.Party).OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync();
        if (focusId.HasValue && !rows.Any(x => x.Id == focusId))
        {
            var focused = await db.Set<Cheque>().Include(x => x.Party).SingleOrDefaultAsync(x => x.Id == focusId);
            if (focused != null) rows.Insert(0, focused);
        }
        ViewBag.Cheques = rows;
        ViewBag.CashAccounts = await treasury.ActiveAccounts();
        return View(await reports.Get("Cheque", from, to, page));
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return View(new CreateChequeViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateChequeViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Create(input)))
            return RedirectToAction(nameof(Index));
        await Choices();
        return View(input);
    }

    private Task Choices()
    {
        return LoadChoices();
    }

    private async Task LoadChoices()
    {
        ViewBag.Parties = await db.Parties.Where(x => x.IsActive).ToListAsync();
        await Task.CompletedTask;
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, ChequeStatus status, int? cashAccountId, DateOnly? cashDate, bool applyFee, string? returnTo)
    {
        await Feedback(() => service.ChangeStatus(id, status, cashAccountId, cashDate, applyFee));
        // The treasury cheque portfolio posts here too and returns to itself.
        return returnTo == "portfolio" ? RedirectToAction("Cheques", "Treasury") : RedirectToAction(nameof(Index));
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
