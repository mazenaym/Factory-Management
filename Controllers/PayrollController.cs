using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class PayrollController(ApplicationDbContext db, PayrollService service, TreasuryService treasury) : FactoryController
{
    public async Task<IActionResult> Index(int page = 1)
    {
        ViewBag.Page = Math.Max(1, page);
        return View(await db.Set<Payroll>().Include(x => x.Lines).OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync());
    }

    public IActionResult Create() => View(new CreatePayrollViewModel());
    [HttpPost]
    public async Task<IActionResult> Create(CreatePayrollViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.GeneratePeriod(input.Date, input.EndDate, input.WorkingDays)))
            return RedirectToAction(nameof(Details), new { id });
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var payroll = await db.Set<Payroll>().Include(x => x.Lines).ThenInclude(x => x.Worker).Include(x => x.PaidFromAccount).SingleOrDefaultAsync(x => x.Id == id);
        ViewBag.CashAccounts = await treasury.ActiveAccounts();
        return payroll == null ? NotFound() : View(payroll);
    }

    [HttpPost]
    public async Task<IActionResult> FinalizePayroll(int id)
    {
        await Feedback(() => service.FinalizePayroll(id));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> MarkPaid(int id, int? cashAccountId, bool applyFee)
    {
        await Feedback(() => service.MarkPaid(id, cashAccountId, applyFee));
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Adjust(int id, int payrollId, decimal amount, string reason)
    {
        await Feedback(() => service.Adjust(id, amount, reason));
        return RedirectToAction(nameof(Details), new { id = payrollId });
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
