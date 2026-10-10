using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ReportsController(ReportService reports, ApplicationDbContext db, ProfitabilityReportService profitability) : Controller
{
    public async Task<IActionResult> Profitability(ProfitabilityFilter filter)
    {
        try
        {
            if (!ModelState.IsValid) throw new BusinessException("مرشحات غير صحيحة؛ راجع التاريخ والأرقام والمرحلة");
            return View(await profitability.Get(filter));
        }
        catch (BusinessException ex)
        {
            ModelState.AddModelError("", ex.Message);
            var parties = await db.Parties.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
            return View(new ProfitabilityReportViewModel
            {
                Filter = filter, Title = "تقارير الربحية — راجع المرشحات أو أدلة التكلفة",
                Items = await db.Items.AsNoTracking().OrderBy(x => x.Name).ToListAsync(),
                Suppliers = parties.Where(x => x.Kind == PartyKind.Supplier).ToList(), Customers = parties.Where(x => x.Kind == PartyKind.Customer).ToList(),
                SourceBatches = await db.Batches.AsNoTracking().Include(x => x.DocumentLine).ThenInclude(x => x.Document)
                    .Where(x => x.DocumentLine.Document.Kind == DocumentKind.Purchase || x.DocumentLine.Document.Kind == DocumentKind.OpeningBalance).OrderBy(x => x.Id).ToListAsync()
            });
        }
    }

    public async Task<IActionResult> Index(string type = "Inventory", DateOnly? from = null, DateOnly? to = null, int page = 1, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null)
    {
        ViewBag.Items = await db.Items.ToListAsync();
        ViewBag.Parties = await db.Parties.ToListAsync();
        ViewBag.Workers = await db.Set<Worker>().ToListAsync();
        ViewBag.Categories = await db.Set<ExpenseCategory>().ToListAsync();
        return View(await reports.Get(type, from, to, page, q, itemId, partyId, workerId, categoryId, status));
    }
}
