using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Controllers;
[Authorize(Policy = "Finance")]
public class AssociationsController(ApplicationDbContext db, AssociationService service, AssociationReadService overview) : FactoryController
{
    public async Task<IActionResult> Index(string? month, int page = 1, int? focusId = null, string? q = null)
    {
        var today = BusinessClock.Today;
        var selected = DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var parsed) && parsed.Year < 9999 ? parsed : today;
        return View(await overview.Overview(selected, today, page, q, focusId));
    }

    public async Task<IActionResult> Create()
    {
        await Choices();
        return View(new CreateAssociationViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateAssociationViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Create(input)))
            return RedirectToAction(nameof(Index));
        await Choices();
        return View(input);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var association = await db.Set<SavingAssociation>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (association == null) return NotFound();
        return View(new EditAssociationViewModel { Id = id, Name = association.Name, MonthlyAmount = association.MonthlyAmount,
            Start = association.Start, Months = association.Months, PayoutTurn = association.PayoutTurn, PaymentDay = association.PaymentDay, Version = Convert.ToBase64String(association.Version) });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditAssociationViewModel input)
    {
        if (ModelState.IsValid && await Attempt(() => service.Edit(input)))
            return RedirectToAction(nameof(Index), new { focusId = input.Id });
        return View(input);
    }

    public async Task<IActionResult> EditInstallment(int id)
    {
        var installment = await db.Set<AssociationInstallment>().AsNoTracking().Include(x => x.SavingAssociation).Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == id);
        if (installment == null) return NotFound();
        return View(new EditAssociationInstallmentViewModel { Id = id, AssociationId = installment.SavingAssociationId, AssociationName = installment.SavingAssociation.Name,
            Period = installment.Period, Paid = installment.Payments.Where(p => p.Correction == null).Sum(x => x.Amount), Amount = installment.Amount, DueDate = installment.DueDate, Version = Convert.ToBase64String(installment.Version) });
    }

    [HttpPost]
    public async Task<IActionResult> EditInstallment(EditAssociationInstallmentViewModel input)
    {
        int associationId = 0;
        if (ModelState.IsValid && await Attempt(async () => associationId = await service.EditInstallment(input)))
            return RedirectToAction(nameof(Index), new { focusId = associationId });
        var installment = await db.Set<AssociationInstallment>().AsNoTracking().Include(x => x.SavingAssociation).Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == input.Id);
        if (installment == null) return NotFound();
        input.AssociationId = installment.SavingAssociationId;
        input.AssociationName = installment.SavingAssociation.Name;
        input.Period = installment.Period;
        input.Paid = installment.Payments.Where(p => p.Correction == null).Sum(x => x.Amount);
        return View(input);
    }

    public async Task<IActionResult> Delete(int id) => await DeletePreview(id, false);
    public async Task<IActionResult> DeleteInstallment(int id) => await DeletePreview(id, true);

    private async Task<IActionResult> DeletePreview(int id, bool installmentOnly)
    {
        var model = new DeleteAssociationViewModel { Id = id, IsInstallment = installmentOnly };
        if (installmentOnly)
        {
            var installment = await db.Set<AssociationInstallment>().AsNoTracking().Include(x => x.SavingAssociation).Include(x => x.Payments).SingleOrDefaultAsync(x => x.Id == id);
            if (installment == null) return NotFound();
            model.AssociationId = installment.SavingAssociationId;
            model.Name = installment.SavingAssociation.Name + " — الدور " + installment.Period;
            model.Amount = installment.Amount;
            model.Paid = installment.Payments.Where(p => p.Correction == null).Sum(x => x.Amount);
            model.Version = Convert.ToBase64String(installment.Version);
        }
        else
        {
            var association = await db.Set<SavingAssociation>().AsNoTracking().AsSplitQuery().Include(x => x.Installments).ThenInclude(x => x.Payments).SingleOrDefaultAsync(x => x.Id == id);
            if (association == null) return NotFound();
            model.AssociationId = id;
            model.Name = association.Name;
            model.Amount = association.Installments.Sum(x => x.Amount);
            model.Paid = association.Installments.Sum(x => x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount));
            model.Version = Convert.ToBase64String(association.Version);
        }
        return View("Delete", model);
    }

    [HttpPost]
    public async Task<IActionResult> ConfirmDelete(DeleteAssociationViewModel input)
    {
        if (!input.Confirmed) ModelState.AddModelError("", "أكد إنك راجعت البيانات قبل الحذف");
        if (ModelState.IsValid && await Attempt(() => service.Delete(input.Id, input.Version, input.IsInstallment)))
        {
            TempData["Success"] = "تم النقل للمحذوفات. تقدر تسترجعه في أي وقت.";
            return RedirectToAction(nameof(Index));
        }
        // Keep the stale version on failure: never silently approve a newly changed record.
        var result = await DeletePreview(input.Id, input.IsInstallment);
        if (result is ViewResult view && view.Model is DeleteAssociationViewModel model) model.Version = input.Version;
        return result;
    }

    public async Task<IActionResult> Trash()
    {
        return View(new AssociationTrashViewModel
        {
            Associations = await db.Set<SavingAssociation>().IgnoreQueryFilters().AsNoTracking().Where(x => x.IsDeleted).OrderByDescending(x => x.UpdatedAt).ToListAsync(),
            Installments = await db.Set<AssociationInstallment>().IgnoreQueryFilters().AsNoTracking().Include(x => x.SavingAssociation).Where(x => x.IsDeleted && !x.SavingAssociation.IsDeleted).OrderByDescending(x => x.UpdatedAt).ToListAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Restore(int id, bool installmentOnly)
    {
        int associationId = 0;
        if (await Attempt(async () => associationId = await service.Restore(id, installmentOnly)))
        {
            TempData["Success"] = "تم الاسترجاع بالدفعات المسجلة سابقاً";
            return RedirectToAction(nameof(Index), new { focusId = associationId });
        }
        TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
        return RedirectToAction(nameof(Trash));
    }

    private Task Choices()
    {
        return LoadChoices();
    }

    private async Task LoadChoices()
    {
        await Task.CompletedTask;
    }

    [HttpPost]
    public async Task<IActionResult> PayInstallment(int id, decimal amount, DateOnly date, Guid requestKey, string? month, int page = 1)
    {
        var installment = await db.Set<AssociationInstallment>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (installment == null) return NotFound();
        if (ModelState.IsValid)
            await Feedback(() => service.PayInstallment(id, amount, date, requestKey));
        else
            TempData["Error"] = "راجع المبلغ وتاريخ الدفع ثم حاول مرة أخرى";
        return RedirectToAction(nameof(Index), new { month, page, focusId = installment.SavingAssociationId });
    }

    private async Task Feedback(Func<Task> action)
    {
        if (!await Attempt(action))
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
    }
}


