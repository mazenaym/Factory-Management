using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ExpensesController(ApplicationDbContext db, ExpenseService service, ReportService reports, ExpenseClassificationService classification, TreasuryService treasury) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1, int? categoryId = null)
    {
        ViewBag.Categories = await db.Set<ExpenseCategory>().OrderBy(x => x.Name).ToListAsync();
        return View(await reports.Get("Expense", from, to, page, categoryId: categoryId));
    }

    public async Task<IActionResult> Create(int? purchaseDocumentId = null)
    {
        await Choices();
        return View(new CreateExpenseViewModel { PurchaseDocumentId = purchaseDocumentId,
            AccountingTreatment = purchaseDocumentId.HasValue ? ExpenseAccountingTreatment.PeriodOperating : null });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateExpenseViewModel input)
    {
        int id = 0;
        if (ModelState.IsValid && await Attempt(async () => id = await service.Create(input)))
            return id > 0 ? RedirectToAction(nameof(Details), new { id }) : RedirectToAction(nameof(Index));
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Details(int id)
    {
        var expense = await Load(id);
        return expense == null ? NotFound() : View(expense);
    }
    public async Task<IActionResult> Review(int id)
    {
        var expense = await Load(id);
        if (expense == null) return NotFound();
        if (expense.AccountingTreatment != null || expense.ClassificationReview != null || expense.Correction != null) return RedirectToAction(nameof(Details), new { id });
        await Choices();
        return View(new ReviewExpenseViewModel { Id = id, Expense = expense, Version = Convert.ToBase64String(expense.Version) });
    }
    [HttpPost]
    public async Task<IActionResult> Review(ReviewExpenseViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => classification.Review(input))) return RedirectToAction(nameof(Details), new { id = input.Id });
        input.Expense = await Load(input.Id);
        if (input.Expense == null) return NotFound();
        await Choices();
        return View(input);
    }
    private Task<Expense?> Load(int id) => db.Set<Expense>().AsNoTracking().Include(x => x.ExpenseCategory).Include(x => x.ClassificationReview)
        .Include(x => x.DirectCostLink).ThenInclude(x => x!.Document).Include(x => x.Document).Include(x => x.InventoryBatch).Include(x => x.PurchaseDocument).SingleOrDefaultAsync(x => x.Id == id);

    private Task Choices()
    {
        return LoadChoices();
    }

    private async Task LoadChoices()
    {
        ViewBag.Categories = await db.Set<ExpenseCategory>().ToListAsync();
        ViewBag.CashAccounts = await treasury.ActiveAccounts();
        ViewBag.Documents = await db.Documents.AsNoTracking().Where(x => x.Status == DocumentStatus.Finalized && (x.Kind == DocumentKind.Sorting || x.Kind == DocumentKind.Production))
            .OrderByDescending(x => x.Id).ToListAsync();
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
