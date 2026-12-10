using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Controllers;
public class HomeController(WorkbenchReadService workbench, FinancialReportService financial, StockAlertService alerts, AgingService aging, OrderReadService orders) : Controller
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        if (!User.IsInRole("Admin") && !User.IsInRole("Owner"))
            return RedirectToAction("Index", "Inventory");
        // TASK-052: current-period net profit and cash position (GL), Admin/Owner only and only once accounting is activated.
        ViewBag.Finance = await financial.Snapshot();
        ViewBag.LowStock = await alerts.LowCount(); // TASK-053 dashboard card
        ViewBag.Overdue = await aging.OverdueTotals(BusinessClock.Today); // TASK-054 "متأخرات" card (Admin/Owner only)
        ViewBag.Orders = await orders.Dashboard(); // TASK-056 order cards
        var today = BusinessClock.Today;
        return View(await workbench.Daily(from ?? today, to ?? today));
    }

    [AllowAnonymous]
    public IActionResult NotFoundPage(int? code) { Response.StatusCode = code ?? 404; return View(); }

    [AllowAnonymous]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
