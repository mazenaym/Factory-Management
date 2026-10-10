using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class ExpensesController(ApplicationDbContext db, ExpenseService service, ReportService reports, ExpenseClassificationService classification) : FactoryController
{
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
    {
        return View(await reports.Get("Expense", from, to, page));
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return View(new CreateExpenseViewModel());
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
        .Include(x => x.DirectCostLink).ThenInclude(x => x!.Document).Include(x => x.Document).Include(x => x.InventoryBatch).SingleOrDefaultAsync(x => x.Id == id);

    private Task Choices()
    {
        return LoadChoices();
    }

    private async Task LoadChoices()
    {
        ViewBag.Categories = await db.Set<ExpenseCategory>().ToListAsync();
        ViewBag.Documents = await db.Documents.AsNoTracking().Where(x => x.Status == DocumentStatus.Finalized && (x.Kind == DocumentKind.Sorting || x.Kind == DocumentKind.Production))
            .OrderByDescending(x => x.Id).ToListAsync();
        var batches = await db.Batches.AsNoTracking().Include(x => x.Item).Include(x => x.DocumentLine).OrderByDescending(x => x.Id).ToListAsync();
        var inputs = await db.Set<TransformationInput>().AsNoTracking().ToListAsync();
        ViewBag.CostBatches = batches;
        ViewBag.BatchOperationMap = batches.ToDictionary(x => x.Id, x => inputs.Where(i => i.BatchId == x.Id).Select(i => i.DocumentId).Append(x.DocumentLine.DocumentId).Distinct().ToArray());
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}
