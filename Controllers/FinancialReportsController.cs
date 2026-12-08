using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;

// TASK-052 financial statements (reports area). Finance (Admin/Owner) only; Employee has no access, no link and no costs.
// Each action returns a plain view model so TASK-059 can add Excel export from the same data.
[Authorize(Policy = "Finance")]
public class FinancialReportsController(FinancialReportService reports) : FactoryController
{
    public async Task<IActionResult> TrialBalance(StatementFilter filter, bool hideZero = true, bool leafOnly = false, bool excludeClosing = false) =>
        await Safe(() => reports.TrialBalance(filter, hideZero, leafOnly, excludeClosing), () => new TrialBalanceViewModel());

    public async Task<IActionResult> IncomeStatement(StatementFilter filter, string? compare) =>
        await Safe(() => reports.IncomeStatement(filter, compare), () => new IncomeStatementViewModel());

    public async Task<IActionResult> BalanceSheet(DateOnly? asOf) => View(await reports.BalanceSheet(asOf));

    public async Task<IActionResult> GeneralLedger(StatementFilter filter, string? prefix, int page = 1) =>
        await Safe(() => reports.GeneralLedger(filter, prefix, page), () => new GeneralLedgerReportViewModel());

    public async Task<IActionResult> Consistency(StatementFilter filter) =>
        await Safe(() => reports.Consistency(filter), () => new ProfitConsistencyViewModel());

    // Invalid filters (e.g. from after to) show the Arabic message on an empty report instead of an error page.
    private async Task<IActionResult> Safe<T>(Func<Task<T>> load, Func<T> empty) where T : StatementViewModel
    {
        try { return View(await load()); }
        catch (BusinessException e)
        {
            ModelState.AddModelError("", e.Message);
            var model = empty();
            (model.From, model.To) = (BusinessClock.Today, BusinessClock.Today);
            return View(model);
        }
    }
}
