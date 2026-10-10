using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Workers;

namespace PlasticFactoryManagement.Tests.Finance;

public static class FinancialCorrectionTests
{
    private static ReverseFinancialViewModel Copy(ReverseFinancialViewModel form) =>
        JsonSerializer.Deserialize<ReverseFinancialViewModel>(JsonSerializer.Serialize(form))!;

    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var today = BusinessClock.Today;
        var date = today.AddDays(-1);
        var category = new ExpenseCategory { Name = "Reversal category" };
        var worker = new Worker { Name = "Reversal worker", StartDate = date, WeeklyWage = 1000 };
        db.AddRange(category, worker);
        await db.SaveChangesAsync();
        var expenseRequest = new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, CategoryId = category.Id, Amount = 125.50m, Date = date, Name = "Reversal expense", Notes = "original expense notes", Reference = "EXP-REVERSE" };
        var advanceRequest = new CreateAdvanceViewModel { WorkerId = worker.Id, Amount = 100, Date = date, Notes = "original advance notes" };
        await services.GetRequiredService<ExpenseService>().Create(expenseRequest);
        await services.GetRequiredService<WorkerAdvanceService>().Create(advanceRequest);
        var expenseId = await db.Set<Expense>().Where(x => x.Reference == "EXP-REVERSE").Select(x => x.Id).SingleAsync();
        var advanceId = await db.Set<WorkerAdvance>().Where(x => x.WorkerId == worker.Id).Select(x => x.Id).SingleAsync();
        var month = new DateOnly(today.Year, today.Month, 1);
        var associationService = services.GetRequiredService<AssociationService>();
        await associationService.Create(new CreateAssociationViewModel { Name = "Reversal association", Date = month, Amount = 100, Months = 1, PayoutTurn = 1, PaymentDay = 1 });
        var installment = await db.Set<AssociationInstallment>().Include(x => x.SavingAssociation).SingleAsync(x => x.SavingAssociation.Name == "Reversal association");
        var paymentRequestKey = Guid.NewGuid();
        await associationService.PayInstallment(installment.Id, 40, date, paymentRequestKey);
        var paymentId = await db.Set<AssociationPayment>().Where(x => x.AssociationInstallmentId == installment.Id).Select(x => x.Id).SingleAsync();

        async Task<ReverseFinancialViewModel> Form(FinancialCorrectionKind kind, int id)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            sp.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            var form = new ReverseFinancialViewModel { Kind = kind, Id = id, Date = today, Reason = "تصحيح تسجيل خاطئ" };
            check(await sp.GetRequiredService<FinancialCorrectionService>().Preview(form), "reversal preview finds " + kind);
            return form;
        }

        async Task<int> Reverse(ReverseFinancialViewModel form)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            sp.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            var accessor = sp.GetRequiredService<IHttpContextAccessor>();
            var previous = accessor.HttpContext;
            accessor.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "finance-reviewer")], "test")) };
            try { return await sp.GetRequiredService<FinancialCorrectionService>().Reverse(form); }
            finally { accessor.HttpContext = previous; }
        }

        var expenseForm = await Form(FinancialCorrectionKind.Expense, expenseId);
        var advanceForm = await Form(FinancialCorrectionKind.WorkerAdvance, advanceId);
        var paymentForm = await Form(FinancialCorrectionKind.AssociationPayment, paymentId);
        var staleAssociationVersion = Convert.ToBase64String((await db.Set<SavingAssociation>().AsNoTracking().SingleAsync(x => x.Id == installment.SavingAssociationId)).Version);
        var dashboard = services.GetRequiredService<DashboardService>();
        var before = await dashboard.Dashboard(date, today);
        var historical = (await dashboard.Dashboard(date, date))["المصروفات"];
        var beforeMonth = await services.GetRequiredService<AssociationReadService>().Overview(month, today);
        var beforeAccounts = await services.GetRequiredService<WorkbenchReadService>().Accounts("customers", null, 1);
        var counts = (await db.Set<Expense>().CountAsync(), await db.Set<WorkerAdvance>().CountAsync(), await db.Set<AssociationPayment>().CountAsync());

        foreach (var (name, change) in new (string, Action<ReverseFinancialViewModel>)[]
        {
            ("reason", f => f.Reason = "  "), ("long reason", f => f.Reason = new string('x', 1001)),
            ("early date", f => f.Date = date.AddDays(-1)), ("future date", f => f.Date = today.AddDays(1)),
            ("stale version", f => f.Version = "stale"), ("missing key", f => f.RequestKey = Guid.Empty),
            ("unknown record", f => f.Id = int.MaxValue), ("invalid kind", f => f.Kind = (FinancialCorrectionKind)999)
        })
        {
            var invalid = Copy(expenseForm);
            invalid.RequestKey = Guid.NewGuid();
            change(invalid);
            await reject(() => Reverse(invalid), "reversal rejects " + name);
        }
        check(!await db.Set<FinancialCorrection>().AnyAsync(), "invalid reversals leave no financial effects");

        var executionStart = DateTime.UtcNow;
        expenseForm.Amount = 999999; // Display-only submitted values cannot change the reversal amount.
        var expenseRace = await Task.WhenAll(Reverse(Copy(expenseForm)), Reverse(Copy(expenseForm)));
        check(expenseRace[0] == expenseRace[1], "concurrent same-key expense reversal returns one result");
        var paymentRace = await Task.WhenAll(Reverse(Copy(paymentForm)), Reverse(Copy(paymentForm)));
        check(paymentRace[0] == paymentRace[1], "concurrent same-key association reversal returns one result");
        async Task<bool> CompetingAdvance()
        {
            var request = Copy(advanceForm);
            request.RequestKey = Guid.NewGuid();
            try { await Reverse(request); return true; }
            catch (BusinessException) { return false; }
        }
        var advanceRace = await Task.WhenAll(CompetingAdvance(), CompetingAdvance());
        check(advanceRace.Count(x => x) == 1, "different keys cannot reverse the same advance twice");
        check(await db.Set<FinancialCorrection>().CountAsync() == 3, "exactly one reversal per original record");
        var corrections = await db.Set<FinancialCorrection>().AsNoTracking().ToListAsync();
        check(corrections.All(x => x.CreatedBy == "finance-reviewer" && x.CreatedAt >= executionStart && x.Date == today && x.Reason == expenseForm.Reason), "reversals record server user, execution time, business date and reason");
        check(corrections.Single(x => x.ExpenseId == expenseId).Amount == -125.50m && corrections.Single(x => x.WorkerAdvanceId == advanceId).Amount == -100 && corrections.Single(x => x.AssociationPaymentId == paymentId).Amount == -40, "reversal amounts exactly negate original amounts");
        check(counts == (await db.Set<Expense>().CountAsync(), await db.Set<WorkerAdvance>().CountAsync(), await db.Set<AssociationPayment>().CountAsync()), "reversal preserves every original record");
        var originalExpense = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == expenseId);
        var originalAdvance = await db.Set<WorkerAdvance>().AsNoTracking().SingleAsync(x => x.Id == advanceId);
        var originalPayment = await db.Set<AssociationPayment>().AsNoTracking().SingleAsync(x => x.Id == paymentId);
        check(originalExpense.Amount == 125.50m && originalExpense.Date == date && originalExpense.Notes == expenseRequest.Notes && originalExpense.Reference == expenseRequest.Reference
            && originalAdvance.Amount == 100 && originalAdvance.DeductedAmount == 0 && originalAdvance.Notes == advanceRequest.Notes && originalPayment.Amount == 40 && originalPayment.Date == date, "original amounts, dates and notes remain unchanged");

        check(await Reverse(expenseForm) == expenseRace[0] && await Reverse(paymentForm) == paymentRace[0], "successful reversal replay returns original result");
        foreach (var form in new[] { expenseForm, advanceForm, paymentForm })
        {
            var duplicate = Copy(form);
            duplicate.RequestKey = Guid.NewGuid();
            await reject(() => Reverse(duplicate), "new key cannot repeat " + form.Kind + " reversal");
        }
        var changed = Copy(expenseForm);
        changed.Reason = "different reason";
        await reject(() => Reverse(changed), "reversal key rejects changed reason");
        changed = Copy(paymentForm);
        changed.RequestKey = expenseForm.RequestKey;
        await reject(() => Reverse(changed), "reversal key cannot switch operation");
        var reusedCreationKey = Copy(expenseForm);
        reusedCreationKey.RequestKey = expenseRequest.RequestKey;
        await reject(() => Reverse(reusedCreationKey), "creation key cannot be reused for reversal");
        check(await db.Set<FinancialCorrection>().CountAsync() == 3, "duplicate and conflicting reversals have no effects");

        var after = await dashboard.Dashboard(date, today);
        check(before["المصروفات"] - after["المصروفات"] == 125.50m && before["السلف المتبقية"] - after["السلف المتبقية"] == 100, "dashboard expense net and advance balance reflect reversal");
        check((await dashboard.Dashboard(date, date))["المصروفات"] == historical, "expense reversal preserves earlier period totals");
        var afterAccounts = await services.GetRequiredService<WorkbenchReadService>().Accounts("customers", null, 1);
        check(beforeAccounts.MonthExpenses - afterAccounts.MonthExpenses == 125.50m, "accounts monthly expenses reflect dated reversal");
        var afterMonth = await services.GetRequiredService<AssociationReadService>().Overview(month, today, focusId: installment.SavingAssociationId);
        check(beforeMonth.MonthPaid - afterMonth.MonthPaid == 40 && afterMonth.MonthRemaining - beforeMonth.MonthRemaining == 40, "association paid and outstanding totals reflect reversal");
        db.ChangeTracker.Clear();
        await reject(() => associationService.Delete(installment.SavingAssociationId, staleAssociationVersion, false), "association reversal invalidates stale delete preview");
        db.ChangeTracker.Clear();
        var reports = services.GetRequiredService<ReportService>();
        var expenseReport = await reports.Get("Expense", date, today, 1, categoryId: category.Id);
        check(expenseReport.Rows.Count == 2 && expenseReport.Rows.Sum(x => decimal.Parse(x[3])) == 0 && expenseReport.ActionLinks.Count == 2
            && expenseReport.Rows.Any(x => x[7] == expenseForm.Reason && x[8] == "finance-reviewer"), "expense report retains original and dated negative audited movement");
        var reversalDayReport = await reports.Get("Expense", today, today, 1, categoryId: category.Id);
        check(reversalDayReport.Rows.Count == 1 && decimal.Parse(reversalDayReport.Rows[0][3]) == -125.50m, "expense report filters reversal by its own date");
        var advanceReport = await reports.Get("Advance", date, today, 1, workerId: worker.Id);
        check(advanceReport.Rows.Single()[2] == "100" && advanceReport.Rows.Single()[4] == "0" && advanceReport.Rows.Single()[5] == "معكوسة", "advance report preserves amount with zero remaining balance");
        var workerController = new WorkersController(db, services.GetRequiredService<WorkerService>());
        var workerDetails = (ViewResult)await workerController.Details(worker.Id);
        check(((WorkerAccountViewModel)workerDetails.Model!).AdvanceBalance == 0 && ((WorkerAccountViewModel)workerDetails.Model!).Advances.Single().Correction != null, "worker account shows corrected balance and retained history");
        var daily = await services.GetRequiredService<WorkbenchReadService>().Daily(date, today);
        check(daily.Recent.Any(x => x.Title == "عكس عملية مالية" && x.Amount < 0), "daily activity exposes reversal history");

        await services.GetRequiredService<ExpenseService>().Create(expenseRequest);
        await services.GetRequiredService<WorkerAdvanceService>().Create(advanceRequest);
        await associationService.PayInstallment(installment.Id, 40, date, paymentRequestKey);
        check(counts == (await db.Set<Expense>().CountAsync(), await db.Set<WorkerAdvance>().CountAsync(), await db.Set<AssociationPayment>().CountAsync()), "creation replay cannot reactivate reversed operations");
        await associationService.PayInstallment(installment.Id, 100, today, Guid.NewGuid());
        await reject(() => associationService.PayInstallment(installment.Id, 1, today, Guid.NewGuid()), "association can repay only reopened balance after reversal");
        var repaid = await services.GetRequiredService<AssociationReadService>().Overview(month, today, focusId: installment.SavingAssociationId);
        check(repaid.Associations.Single(x => x.Id == installment.SavingAssociationId).Installments.Single().Payments.Where(x => x.Correction == null).Sum(x => x.Amount) == 100, "association replacement payment has correct net balance");

        // Existing settled advances and draft-dependent advances cannot be silently changed.
        var settled = await db.Set<WorkerAdvance>().Where(x => x.DeductedAmount > 0).OrderBy(x => x.Id).FirstAsync();
        var settledForm = await Form(FinancialCorrectionKind.WorkerAdvance, settled.Id);
        await reject(() => Reverse(settledForm), "deducted advance cannot be reversed");
        var protectedAdvance = new WorkerAdvance { WorkerId = worker.Id, Date = date, Amount = 50 };
        var draft = new PlasticFactoryManagement.Models.Workers.Payroll { Number = "REVERSAL-DRAFT", Start = today, End = today.AddDays(6), WorkingDays = 1,
            Lines = [new() { WorkerId = worker.Id, BaseWage = 1000, AdvanceDeduction = 50, Net = 950 }] };
        db.AddRange(protectedAdvance, draft);
        await db.SaveChangesAsync();
        var draftForm = await Form(FinancialCorrectionKind.WorkerAdvance, protectedAdvance.Id);
        await reject(() => Reverse(draftForm), "draft payroll protects its pending advance deduction");
        check(!await db.Set<FinancialCorrection>().AnyAsync(x => x.WorkerAdvanceId == protectedAdvance.Id)
            && !await db.Set<FinancialRequest>().AnyAsync(x => x.RequestKey == draftForm.RequestKey), "blocked reversal leaves no correction or consumed key");
        // Once the draft no longer claims a deduction, the rejected request can be corrected safely.
        draft.Lines.Single().AdvanceDeduction = 0;
        draft.Lines.Single().Net = 1000;
        await db.SaveChangesAsync();
        await Reverse(draftForm);
        db.ChangeTracker.Clear();
        await services.GetRequiredService<PayrollService>().FinalizePayroll(draft.Id);
        check(!await db.Set<AdvanceDeduction>().AnyAsync(x => x.WorkerAdvanceId == protectedAdvance.Id || x.WorkerAdvanceId == advanceId), "payroll finalization never deducts reversed advances");

        var nextWeek = today.AddDays(7);
        var activeWorkers = await db.Set<Worker>().Where(x => x.IsActive && x.StartDate <= nextWeek.AddDays(6)).Select(x => x.Id).ToListAsync();
        foreach (var workerId in activeWorkers)
            db.Add(new Attendance { WorkerId = workerId, Date = nextWeek, Status = AttendanceStatus.Present, DayFraction = 1 });
        await db.SaveChangesAsync();
        var payrollService = services.GetRequiredService<PayrollService>();
        var nextPayrollId = await payrollService.Generate(nextWeek, 1);
        var nextLine = await db.Set<PayrollLine>().SingleAsync(x => x.PayrollId == nextPayrollId && x.WorkerId == worker.Id);
        check(nextLine.AdvanceDeduction == 0 && nextLine.Net == 1000, "payroll generation excludes reversed advance balances");
        // Even a stale or imported draft claiming an already-reversed advance cannot finalize.
        nextLine.AdvanceDeduction = 10;
        nextLine.Net = 990;
        await db.SaveChangesAsync();
        await reject(() => payrollService.FinalizePayroll(nextPayrollId), "payroll cannot consume reversed advances from a stale draft");
        check(!await db.Set<AdvanceDeduction>().AnyAsync(x => x.WorkerAdvanceId == protectedAdvance.Id || x.WorkerAdvanceId == advanceId)
            && await db.Set<PlasticFactoryManagement.Models.Workers.Payroll>().AnyAsync(x => x.Id == nextPayrollId && x.Status == PayrollStatus.Draft), "stale payroll finalization rolls back without advance deductions");

        using (var duplicateScope = services.CreateScope())
        {
            var duplicateDb = duplicateScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            duplicateDb.Database.SetConnectionString(db.Database.GetConnectionString());
            duplicateDb.Add(new FinancialCorrection { ExpenseId = expenseId, Amount = -125.50m, Date = today, Reason = "duplicate direct write" });
            var blocked = false;
            try { await duplicateDb.SaveChangesAsync(); }
            catch (DbUpdateException) { blocked = true; }
            check(blocked, "database unique constraint prevents a second reversal");
        }

        db.ChangeTracker.Clear();
        var parent = await db.Set<SavingAssociation>().AsNoTracking().SingleAsync(x => x.Id == installment.SavingAssociationId);
        await associationService.Delete(parent.Id, Convert.ToBase64String(parent.Version), false);
        var repaidRecord = await db.Set<AssociationPayment>().IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.AssociationInstallmentId == installment.Id && x.Id != paymentId);
        await reject(() => Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.AssociationPayment, Id = repaidRecord.Id, Version = Convert.ToBase64String(repaidRecord.Version), Date = today, Reason = "deleted association" }), "restore deleted association before reversing its payment");
        await associationService.Restore(parent.Id, false);
        var restored = await services.GetRequiredService<AssociationReadService>().Overview(month, today, focusId: parent.Id);
        check(restored.Associations.Single(x => x.Id == parent.Id).Installments.Single().Payments.Where(x => x.Correction == null).Sum(x => x.Amount) == 100
            && await db.Set<FinancialCorrection>().AnyAsync(x => x.AssociationPaymentId == paymentId), "association restore preserves reversal history and corrected balance");
    }
}
