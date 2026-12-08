using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class WorkerAdvancesController(ApplicationDbContext db, WorkerAdvanceService service, ReportService reports, TreasuryService treasury) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
    {
        return View(await reports.Get("Advance", from, to, page));
    }

    public async Task<IActionResult> Create(int? workerId)
    {
        await Choices();
        return View(new CreateAdvanceViewModel { WorkerId = workerId ?? 0 });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateAdvanceViewModel input)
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
        ViewBag.Workers = await db.Set<Worker>().Where(x => x.IsActive).ToListAsync();
        ViewBag.CashAccounts = await treasury.ActiveAccounts();
        await Task.CompletedTask;
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
