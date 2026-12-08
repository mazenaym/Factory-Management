using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Accounting;

// TASK-052: fiscal years, period closing and guard, year-end closing, financial statements, concurrency, upgrade.
public static class FiscalPeriodTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var checks = 0;
        void Check(bool ok, string name) { check(ok, "TASK-052 " + name); checks++; }
        async Task Reject(Func<Task> action, string name) { await reject(action, "TASK-052 " + name); checks++; }
        await Isolated(provider, connection, "Fiscal", (db, sp, cs) => Scenario(db, sp, provider, cs, Check, Reject));
        await Isolated(provider, connection, "FiscalCrossMonth", (db, sp, cs) => CrossMonth(db, sp, provider, cs, Check, Reject));
        await Upgrade(provider, connection, Check);
        Authorization(Check);
        Console.WriteLine($"TASK-052: {checks} fiscal period and statement checks passed.");
    }

    private static async Task Isolated(IServiceProvider provider, string connection, string name, Func<ApplicationDbContext, IServiceProvider, string, Task> body)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var cs = new SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_" + name + "_" + Guid.NewGuid().ToString("N") }.ConnectionString;
        db.Database.SetConnectionString(cs);
        try
        {
            await db.Database.MigrateAsync();
            await body(db, sp, cs);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private static async Task<decimal> Gl(ApplicationDbContext db, int account, DateOnly? upTo = null) =>
        await db.Set<JournalLine>().Where(x => x.AccountId == account && (upTo == null || x.JournalEntry.Date <= upTo)).SumAsync(x => x.Debit - x.Credit);

    private static async Task Statements(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, string stage, DateOnly from, DateOnly to)
    {
        db.ChangeTracker.Clear();
        var reports = sp.GetRequiredService<FinancialReportService>();
        var tb = await reports.TrialBalance(new StatementFilter { From = from, To = to }, true, false, false);
        check(tb.Balanced && tb.OpeningDebit == tb.OpeningCredit && tb.MovementDebit == tb.MovementCredit && tb.ClosingDebit == tb.ClosingCredit,
            $"trial balance totals balance ({stage})");
        check(tb.MovementDebit == await db.Set<JournalLine>().Where(x => x.JournalEntry.Date >= from && x.JournalEntry.Date <= to).SumAsync(x => x.Debit),
            $"trial balance movement equals the journal lines of the range ({stage})");
        var roots = tb.Rows.Where(x => x.Depth == 0).ToList();
        foreach (var root in roots)
        {
            var leaves = tb.Rows.Where(x => x.IsPosting && x.Code.StartsWith(root.Code)).Sum(x => x.ClosingDebit - x.ClosingCredit);
            check(root.ClosingDebit - root.ClosingCredit == leaves, $"parent {root.Code} rolls up its posting accounts ({stage})");
        }
        var bs = await reports.BalanceSheet(to);
        check(bs.Balanced && bs.TotalAssets == bs.TotalLiabilities + bs.TotalEquity + bs.CurrentProfit, $"balance sheet: assets = liabilities + equity + current profit ({stage})");
        var consistency = await reports.Consistency(new StatementFilter { From = from, To = to });
        check(consistency.Residual == 0, $"profit consistency panel explains every difference between GL and sales-COGS gross profit ({stage}): residual {consistency.Residual}");
    }

    private static async Task Scenario(ApplicationDbContext db, IServiceProvider sp, IServiceProvider provider, string cs, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var accounting = sp.GetRequiredService<AccountingService>();
        var fiscal = sp.GetRequiredService<FiscalService>();
        var journal = sp.GetRequiredService<JournalPostingService>();
        var reports = sp.GetRequiredService<FinancialReportService>();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var sales = sp.GetRequiredService<SalesService>();
        var ledger = sp.GetRequiredService<LedgerService>();
        var expenses = sp.GetRequiredService<ExpenseService>();
        var treasury = sp.GetRequiredService<TreasuryService>();
        var advances = sp.GetRequiredService<WorkerAdvanceService>();
        var payrolls = sp.GetRequiredService<PayrollService>();
        var cancel = sp.GetRequiredService<CancellationService>();
        var corrections = sp.GetRequiredService<FinancialCorrectionService>();
        var opening = sp.GetRequiredService<OpeningInventoryService>();
        var cheques = sp.GetRequiredService<ChequeService>();
        var guard = sp.GetRequiredService<PeriodGuard>();

        async Task RejectWith(Func<Task> action, string fragment, string name)
        {
            var message = "";
            try { await action(); }
            catch (BusinessException e) { message = e.Message; }
            check(message.Contains(fragment), name + (message.Length == 0 ? " (not rejected)" : " — " + message));
        }

        var raw = new Item { Code = "FY-RAW", Name = "FY raw", Stage = MaterialStage.Mixed };
        var sorted = new Item { Code = "FY-SRT", Name = "FY sorted", Stage = MaterialStage.SortedRaw };
        var granulated = new Item { Code = "FY-GRN", Name = "FY granulated", Stage = MaterialStage.Granulated };
        var supplier = new Party { Name = "FY supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "FY customer", Kind = PartyKind.Customer };
        var stage = new ProductionStage { Name = "FY stage" };
        var category = new ExpenseCategory { Name = "FY utilities" };
        var worker = new Worker { Name = "FY worker", StartDate = new DateOnly(2024, 1, 1), WeeklyWage = 700 };
        db.AddRange(raw, sorted, granulated, supplier, customer, stage, category, worker);
        await db.SaveChangesAsync();
        var cashAccounts = await db.Set<CashAccount>().AsNoTracking().ToListAsync();
        var cash = cashAccounts.Single(x => x.IsDefaultForCash);
        var bank = cashAccounts.Single(x => x.IsDefaultForBank);

        // Before activation nothing is enforced and no fiscal year exists.
        check(!await guard.Enforced() && !await db.Set<FiscalYear>().AnyAsync(), "before activation the period guard is not enforced and no fiscal year exists");
        check(await reports.Snapshot() == null, "dashboard finance snapshot is hidden while accounting is not activated");
        var pre = new DateOnly(2025, 2, 10);
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = cash.Id, Date = pre.AddDays(-5), Amount = 100000 });
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = bank.Id, Date = pre.AddDays(-5), Amount = 50000 });
        var prePurchase = await purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = pre, Lines = [new() { ItemId = raw.Id, Quantity = 2000, UnitPrice = 2 }] });
        var preSale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = pre.AddDays(1), Lines = [new() { ItemId = raw.Id, Quantity = 100, UnitPrice = 5 }] });

        // Cutover seeds the fiscal year of the cutover date (and every later calendar year up to today).
        var activation = new DateOnly(2025, 3, 1);
        await accounting.Activate(new ActivationViewModel { Date = activation, Confirm = true });
        db.ChangeTracker.Clear();
        var years = await db.Set<FiscalYear>().AsNoTracking().Include(x => x.Periods).OrderBy(x => x.StartDate).ToListAsync();
        check(years.First().Name == "2025" && years.Last().StartDate.Year == BusinessClock.Today.Year && years.All(y => y.Periods.Count == 12 && y.Status == FiscalYearStatus.Open),
            "activation seeds the cutover fiscal year and later years, 12 open monthly periods each");
        check(years.Zip(years.Skip(1)).All(p => p.Second.StartDate == p.First.EndDate.AddDays(1))
              && years.SelectMany(y => y.Periods).OrderBy(x => x.StartDate).Zip(years.SelectMany(y => y.Periods).OrderBy(x => x.StartDate).Skip(1)).All(p => p.Second.StartDate == p.First.EndDate.AddDays(1)),
            "fiscal years and periods have no gaps and no overlaps");
        check(await db.Set<PeriodStatusLog>().CountAsync(x => x.Action == PeriodAction.YearCreated) == years.Count, "every seeded year is logged");
        check(await guard.Enforced(), "the guard is enforced once accounting is activated");
        var nextYear = await fiscal.CreateNextYear();
        var created = await db.Set<FiscalYear>().AsNoTracking().Include(x => x.Periods).SingleAsync(x => x.Id == nextYear);
        check(created.StartDate == years.Last().EndDate.AddDays(1) && created.Periods.Count == 12, "the next fiscal year starts the day after the last one ends, with 12 periods");
        await reject(() => fiscal.CreateNextYear(), "a year beyond next year cannot be created");
        await RejectWith(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = new DateOnly(BusinessClock.Today.Year + 2, 1, 5), Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }),
            "لا توجد سنة مالية", "a date outside every fiscal year is rejected with an Arabic message");

        // Operations of 2025.
        var apr = new DateOnly(2025, 4, 10);
        var may = new DateOnly(2025, 5, 12);
        var jun = new DateOnly(2025, 6, 8);
        await purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = apr, Paid = 500, PaymentMethod = PaymentMethod.Cash, Lines = [new() { ItemId = raw.Id, Quantity = 1000, UnitPrice = 3 }] });
        var maySale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = may, Paid = 200, PaymentMethod = PaymentMethod.Cash, Lines = [new() { ItemId = raw.Id, Quantity = 300, UnitPrice = 7 }] });
        var mayCancelledSale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = may, Lines = [new() { ItemId = raw.Id, Quantity = 10, UnitPrice = 7 }] });
        var mayReceipt = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = may, Amount = 300, Method = PaymentMethod.Cash });
        var mayExpense = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = may, CategoryId = category.Id, Name = "FY electricity", Amount = 120, Method = PaymentMethod.Cash });
        await advances.Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = may, Amount = 80 });
        var mayAdvance = await db.Set<WorkerAdvance>().Where(x => x.Amount == 80).Select(x => x.Id).SingleAsync();
        var mayTransfer = await treasury.Transfer(new CreateTransferViewModel { Date = may, FromAccountId = cash.Id, ToAccountId = bank.Id, Amount = 1000 });
        var rent = (await db.Set<Account>().SingleAsync(x => x.Code == "6205")).Id;
        var owner = (await db.Set<Account>().SingleAsync(x => x.Code == "3104")).Id;
        ManualEntryViewModel Manual(DateOnly date) => new() { Date = date, Description = "FY owner paid rent", Lines = [new() { AccountId = rent, Debit = 50 }, new() { AccountId = owner, Credit = 50 }] };
        var mayManual = await accounting.Manual(Manual(may));
        await sp.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel { Date = jun, ProductionStageId = stage.Id, OtherDirectCost = 40,
            Inputs = [new() { ItemId = raw.Id, Quantity = 200 }], Lines = [new() { ItemId = granulated.Id, Quantity = 200 }] });
        await sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = jun, CostPerKg = 0.25m, WasteKg = 5, WasteReason = "dust",
            Inputs = [new() { ItemId = raw.Id, Quantity = 100 }], Lines = [new() { ItemId = sorted.Id, Quantity = 95 }] });
        var junSale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = jun, Lines = [new() { ItemId = granulated.Id, Quantity = 100, UnitPrice = 12 }] });
        for (var day = 0; day < 7; day++)
            db.Add(new Attendance { WorkerId = worker.Id, Date = jun.AddDays(day), Status = AttendanceStatus.Present, DayFraction = 1 });
        await db.SaveChangesAsync();
        var payrollId = await payrolls.GeneratePeriod(jun, jun.AddDays(6));
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 40, Date = jun, DueDate = jun, Reference = "FY-CHQ-1", Bank = "B" });
        var cheque = await db.Set<Cheque>().AsNoTracking().SingleAsync(x => x.Number == "FY-CHQ-1");
        await Statements(db, sp, check, "after 2025 operations", activation, BusinessClock.Today);

        // Period closing: in order, only after the period ended.
        var periods = await db.Set<FiscalPeriod>().AsNoTracking().ToDictionaryAsync(x => x.Name, x => x.Id);
        var current = await db.Set<FiscalPeriod>().AsNoTracking().SingleAsync(x => x.StartDate <= BusinessClock.Today && x.EndDate >= BusinessClock.Today);
        await reject(() => fiscal.ClosePeriod(current.Id), "a period cannot be closed before it ends");
        await reject(() => fiscal.ClosePeriod(periods["2025/04"]), "periods close in order (earlier open period blocks)");
        await fiscal.ClosePeriod(periods["2025/01"]);
        await fiscal.ClosePeriod(periods["2025/02"]);
        await fiscal.ClosePeriod(periods["2025/03"]);
        await fiscal.ClosePeriod(periods["2025/04"]);
        await fiscal.ClosePeriod(periods["2025/05"]);
        await reject(() => fiscal.ClosePeriod(periods["2025/05"]), "a closed period cannot be closed twice");
        db.ChangeTracker.Clear();
        var closedMay = await db.Set<FiscalPeriod>().AsNoTracking().SingleAsync(x => x.Id == periods["2025/05"]);
        check(closedMay.Status == FiscalPeriodStatus.Closed && closedMay.ClosedAt != null && closedMay.ClosedBy != null, "closing stores ClosedAt / ClosedBy");
        check(await db.Set<PeriodStatusLog>().CountAsync(x => x.Action == PeriodAction.PeriodClosed) == 5, "each period closing is logged");

        // A closed period rejects every posting type and every cancellation.
        int Count<T>() where T : class => db.Set<T>().Count();
        var before = (Count<JournalEntry>(), Count<MaterialDocument>(), Count<CashTransaction>(), Count<LedgerEntry>(), Count<FinancialCorrection>());
        const string closedText = "الفترة المالية 2025/05";
        await RejectWith(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = may, Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }), closedText, "closed period rejects a purchase");
        await RejectWith(() => sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = may, Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }), closedText, "closed period rejects a sale");
        await RejectWith(() => sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = may, CostPerKg = 0.1m, WasteKg = 0, Inputs = [new() { ItemId = raw.Id, Quantity = 1 }], Lines = [new() { ItemId = sorted.Id, Quantity = 1 }] }), closedText, "closed period rejects sorting");
        await RejectWith(() => sp.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel { Date = may, ProductionStageId = stage.Id, Inputs = [new() { ItemId = raw.Id, Quantity = 1 }], Lines = [new() { ItemId = granulated.Id, Quantity = 1 }] }), closedText, "closed period rejects production");
        await RejectWith(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = may, Amount = 10, Method = PaymentMethod.Cash }), closedText, "closed period rejects a payment");
        await RejectWith(() => expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = may, CategoryId = category.Id, Name = "late", Amount = 5, Method = PaymentMethod.Cash }), closedText, "closed period rejects an expense");
        await RejectWith(() => advances.Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = may, Amount = 5 }), closedText, "closed period rejects a worker advance");
        await RejectWith(() => treasury.Transfer(new CreateTransferViewModel { Date = may, FromAccountId = cash.Id, ToAccountId = bank.Id, Amount = 5 }), closedText, "closed period rejects a transfer");
        await RejectWith(() => opening.Create(new() { ItemId = raw.Id, Stage = raw.Stage, Quantity = 1, HistoricalCost = 1, Date = may }), closedText, "closed period rejects opening stock");
        await RejectWith(() => opening.Create(new() { ItemId = raw.Id, Stage = raw.Stage, Quantity = 1, HistoricalCost = 1, Date = pre }), "الفترة المالية 2025/03", "pre-cutover opening stock is checked at the (closed) cutover period");
        var newBank = await treasury.Save(new CashAccountFormViewModel { Name = "FY second bank", Type = CashAccountType.Bank });
        await RejectWith(() => treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = newBank, Date = may, Amount = 10 }), closedText, "closed period rejects a cash opening balance");
        await RejectWith(() => sp.GetRequiredService<CustomerService>().Save(new EditCustomerViewModel { Name = "FY late customer", OpeningBalance = 10, StartDate = may }), closedText, "closed period rejects a party opening balance");
        await RejectWith(() => accounting.Manual(Manual(may)), closedText, "closed period rejects a manual journal entry");
        const string guidance = "الفترة المفتوحة الحالية";
        await RejectWith(() => cancel.Cancel(mayCancelledSale, "late cancel"), guidance, "cancelling a document of a closed period is rejected with guidance to correct in the open period");
        await RejectWith(() => cancel.Cancel(prePurchase, "late cancel"), guidance, "cancelling a pre-cutover document whose balance sits in a closed cutover period is rejected");
        await RejectWith(() => ledger.CancelPayment(mayReceipt, "late cancel"), guidance, "cancelling a payment of a closed period is rejected");
        await RejectWith(() => treasury.CancelTransfer(mayTransfer, "late cancel"), guidance, "cancelling a transfer of a closed period is rejected");
        var expenseRow = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == mayExpense);
        await RejectWith(() => corrections.Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = mayExpense, Version = Convert.ToBase64String(expenseRow.Version), Date = BusinessClock.Today, Reason = "late" }), guidance, "reversing an expense of a closed period is rejected");
        var advanceRow = await db.Set<WorkerAdvance>().AsNoTracking().SingleAsync(x => x.Id == mayAdvance);
        await RejectWith(() => corrections.Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.WorkerAdvance, Id = mayAdvance, Version = Convert.ToBase64String(advanceRow.Version), Date = BusinessClock.Today, Reason = "late" }), guidance, "reversing an advance of a closed period is rejected");
        await RejectWith(() => accounting.ReverseManual(new ReverseEntryViewModel { Id = mayManual, Date = BusinessClock.Today, Reason = "late" }), guidance, "reversing a manual entry of a closed period is rejected");
        db.ChangeTracker.Clear();
        check(before == (Count<JournalEntry>(), Count<MaterialDocument>(), Count<CashTransaction>(), Count<LedgerEntry>(), Count<FinancialCorrection>()),
            "rejected postings and cancellations leave no document, movement, ledger row or journal entry");

        // Today-dated postings (cheque cashing, payroll finalize, cancellations) against a closed current period.
        await db.Set<FiscalPeriod>().Where(x => x.Id == current.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Status, FiscalPeriodStatus.Closed).SetProperty(p => p.ClosedAt, DateTime.UtcNow));
        var currentText = "الفترة المالية " + current.Name;
        await RejectWith(() => cheques.ChangeStatus(cheque.Id, ChequeStatus.Cashed, bank.Id), currentText, "closed current period rejects cheque cashing");
        await RejectWith(() => payrolls.FinalizePayroll(payrollId), currentText, "closed current period rejects payroll finalization");
        await RejectWith(() => cancel.Cancel(junSale, "x"), currentText, "closed current period rejects a cancellation (reversal dated today) of an open-period document");
        await db.Set<FiscalPeriod>().Where(x => x.Id == current.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.Status, FiscalPeriodStatus.Open).SetProperty(p => p.ClosedAt, (DateTime?)null));
        await cheques.ChangeStatus(cheque.Id, ChequeStatus.Cashed, bank.Id);
        await payrolls.FinalizePayroll(payrollId);
        await payrolls.MarkPaid(payrollId, bank.Id);
        check(await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Cheque) && await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.PayrollPayment),
            "cheque cashing and payroll post again once the current period is open");

        // Lock / unlock / reopen (reason required, logged) and repost.
        await fiscal.LockPeriod(periods["2025/05"]);
        await reject(() => fiscal.ReopenPeriod(new PeriodReasonInput { Id = periods["2025/05"], Reason = "x" }), "a locked period must be unlocked before reopening");
        await reject(() => fiscal.UnlockPeriod(new PeriodReasonInput { Id = periods["2025/05"], Reason = " " }), "unlocking requires a reason");
        await fiscal.UnlockPeriod(new PeriodReasonInput { Id = periods["2025/05"], Reason = "audit adjustment" });
        await reject(() => fiscal.ReopenPeriod(new PeriodReasonInput { Id = periods["2025/05"] }), "reopening requires a reason");
        await fiscal.ReopenPeriod(new PeriodReasonInput { Id = periods["2025/05"], Reason = "late supplier invoice" });
        db.ChangeTracker.Clear();
        var reopenLog = await db.Set<PeriodStatusLog>().AsNoTracking().OrderByDescending(x => x.Id).FirstAsync();
        check(reopenLog.Action == PeriodAction.PeriodReopened && reopenLog.Reason == "late supplier invoice" && reopenLog.FiscalPeriodId == periods["2025/05"], "reopening is logged with its reason");
        var latePurchase = await purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = may, Lines = [new() { ItemId = raw.Id, Quantity = 10, UnitPrice = 3 }] });
        check(await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Purchase && x.SourceId == latePurchase && x.Date == may), "after reopening, a posting in the period is accepted");
        await cancel.Cancel(mayCancelledSale, "customer refused");
        check(await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == JournalSourceType.Sale && x.SourceId == mayCancelledSale), "after reopening, the cancellation is accepted and reversed");
        await fiscal.ClosePeriod(periods["2025/05"]);
        await Statements(db, sp, check, "after reopen and repost", activation, BusinessClock.Today);

        // Year-end closing wizard.
        var year2025 = years.First();
        var preview = (await fiscal.ClosePreview(year2025.Id))!;
        check(!preview.CanClose && preview.Checks.Any(c => !c.Ok && c.Text.Contains("2025/06")), "close wizard lists the periods still open");
        await reject(() => fiscal.CloseYear(new YearCloseInput { Id = year2025.Id, RequestKey = Guid.NewGuid(), Confirm = true }), "a year with open periods (other than the last) cannot be closed");
        foreach (var m in new[] { "06", "07", "08", "09", "10", "11" }) await fiscal.ClosePeriod(periods["2025/" + m]);
        preview = (await fiscal.ClosePreview(year2025.Id))!;
        var income2025 = await reports.IncomeStatement(new StatementFilter { YearId = year2025.Id }, "none");
        check(preview.CanClose && preview.NetProfit == income2025.NetProfit && preview.Lines.Count > 0, "close wizard previews the net result of the income statement");
        var yearEnd = year2025.EndDate;
        var closeKey = Guid.NewGuid();
        await fiscal.CloseYear(new YearCloseInput { Id = year2025.Id, RequestKey = closeKey, Confirm = true });
        check(await fiscal.CloseYear(new YearCloseInput { Id = year2025.Id, RequestKey = closeKey, Confirm = true }) == year2025.Id && await db.Set<JournalEntry>().CountAsync(x => x.SourceType == JournalSourceType.YearClosing) == 1,
            "year close replay with the same request key posts nothing twice");
        await reject(() => fiscal.CloseYear(new YearCloseInput { Id = year2025.Id, RequestKey = Guid.NewGuid(), Confirm = true }), "a closed year cannot be closed again");
        db.ChangeTracker.Clear();
        var closedYear = await db.Set<FiscalYear>().AsNoTracking().Include(x => x.Periods).SingleAsync(x => x.Id == year2025.Id);
        var s = await journal.Settings();
        var plAccounts = await db.Set<Account>().Where(x => x.Type == AccountType.Revenue || x.Type == AccountType.Expense).Select(x => x.Id).ToListAsync();
        Task<List<decimal>> PlBalances() => db.Set<JournalLine>().Where(x => plAccounts.Contains(x.AccountId) && x.JournalEntry.Date <= yearEnd).GroupBy(x => x.AccountId).Select(g => g.Sum(x => x.Debit - x.Credit)).ToListAsync();
        var plBalances = await PlBalances();
        check(closedYear.Status == FiscalYearStatus.Closed && closedYear.ClosingEntryId != null && closedYear.Periods.All(x => x.Status == FiscalPeriodStatus.Locked), "year close marks the year Closed and locks every period");
        check(plBalances.All(x => x == 0), "year-end closing zeroes every revenue and expense account");
        var closing = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == closedYear.ClosingEntryId);
        check(closing.Date == yearEnd && closing.SourceType == JournalSourceType.YearClosing && closing.Lines.Sum(x => x.Debit) == closing.Lines.Sum(x => x.Credit)
            && -closing.Lines.Where(x => x.AccountId == s.RetainedEarningsAccountId).Sum(x => x.Debit - x.Credit) == income2025.NetProfit,
            "one balanced closing entry moves the net profit into retained earnings");
        var after2025 = await reports.IncomeStatement(new StatementFilter { YearId = year2025.Id }, "none");
        check(after2025.NetProfit == income2025.NetProfit, "the income statement of a closed year still shows its result (closing entry excluded)");
        var bsYearEnd = await reports.BalanceSheet(yearEnd);
        check(bsYearEnd.Balanced && bsYearEnd.CurrentProfit == 0 && bsYearEnd.ProfitSince == yearEnd.AddDays(1), "balance sheet at year end balances with the result inside retained earnings");
        await Statements(db, sp, check, "after year-end closing", activation, BusinessClock.Today);
        var tbExcluding = await reports.TrialBalance(new StatementFilter { YearId = year2025.Id }, true, true, true);
        check(tbExcluding.Balanced && tbExcluding.Rows.Any(x => x.AccountId == s.SalesRevenueAccountId && x.ClosingCredit > 0), "pre-closing trial balance still shows the revenue of the closed year");
        await RejectWith(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = new DateOnly(2025, 12, 20), Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }),
            "الفترة المالية 2025/12", "after year close the last period is locked too");
        await reject(() => fiscal.ReopenPeriod(new PeriodReasonInput { Id = periods["2025/12"], Reason = "x" }), "a period of a closed year cannot be reopened");

        // Reopening the year posts a reversal and deletes nothing; closing again works.
        await reject(() => fiscal.ReopenYear(new YearCloseInput { Id = year2025.Id, RequestKey = Guid.NewGuid() }), "reopening a year requires a reason");
        await fiscal.ReopenYear(new YearCloseInput { Id = year2025.Id, RequestKey = Guid.NewGuid(), Reason = "auditor adjustment" });
        db.ChangeTracker.Clear();
        var reopened = await db.Set<FiscalYear>().AsNoTracking().Include(x => x.Periods).SingleAsync(x => x.Id == year2025.Id);
        var original = await db.Set<JournalEntry>().AsNoTracking().SingleAsync(x => x.Id == closing.Id);
        check(reopened.Status == FiscalYearStatus.Open && reopened.ClosingEntryId == null && reopened.Periods.All(x => x.Status == FiscalPeriodStatus.Closed)
            && original.Status == JournalStatus.Reversed && await db.Set<JournalEntry>().AnyAsync(x => x.ReversalOfEntryId == closing.Id && x.OriginalSourceType == JournalSourceType.YearClosing),
            "reopening the year keeps the closing entry, posts its reversal and returns the periods to Closed");
        check(-(await Gl(db, s.SalesRevenueAccountId, yearEnd)) > 0 && await Gl(db, s.RetainedEarningsAccountId) == 0, "after reopening, revenue balances are restored and retained earnings return to zero");
        check(await db.Set<PeriodStatusLog>().AnyAsync(x => x.Action == PeriodAction.YearReopened && x.Reason == "auditor adjustment" && x.JournalEntryId != null), "year reopening is logged with its reason and reversal entry");
        await fiscal.CloseYear(new YearCloseInput { Id = year2025.Id, RequestKey = Guid.NewGuid(), Confirm = true });
        check(await db.Set<JournalEntry>().CountAsync(x => x.SourceType == JournalSourceType.YearClosing) == 2 && (await PlBalances()).All(x => x == 0), "the year closes again with a new closing entry");
        await Statements(db, sp, check, "after reopen and re-close of the year", activation, BusinessClock.Today);

        // Concurrency: closing and posting serialize on the posting lock.
        foreach (var month in Enumerable.Range(1, 3))
        {
            var start = new DateOnly(2026, month, 1);
            if (start.AddMonths(1) > BusinessClock.Today) break;
            var periodId = await db.Set<FiscalPeriod>().Where(x => x.StartDate == start).Select(x => x.Id).SingleAsync();
            async Task<bool> Post()
            {
                using var scope = provider.CreateScope();
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(cs);
                try { await scope.ServiceProvider.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = start.AddDays(14), Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }); return true; }
                catch (BusinessException) { return false; }
            }
            async Task Close()
            {
                using var scope = provider.CreateScope();
                scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(cs);
                await scope.ServiceProvider.GetRequiredService<FiscalService>().ClosePeriod(periodId);
            }
            var tasks = new[] { Post(), Post(), Close().ContinueWith(t => { t.GetAwaiter().GetResult(); return true; }), Post() };
            await Task.WhenAll(tasks);
            db.ChangeTracker.Clear();
            var p = await db.Set<FiscalPeriod>().AsNoTracking().SingleAsync(x => x.Id == periodId);
            var late = await db.Set<JournalEntry>().AnyAsync(x => x.Date >= p.StartDate && x.Date <= p.EndDate && x.CreatedAt > p.ClosedAt);
            check(p.Status == FiscalPeriodStatus.Closed && !late, $"concurrent closing and posting ({p.Name}): no entry lands in the period after it closed");
            await RejectWith(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = start.AddDays(3), Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }),
                "الفترة المالية " + p.Name, $"posting after concurrent closing is rejected ({p.Name})");
        }

        // Dashboard snapshot (Admin/Owner only, activated only): GL cash equals the treasury balances.
        var snapshot = await reports.Snapshot();
        check(snapshot != null && snapshot.Cash == await db.Set<CashAccount>().SumAsync(x => x.CurrentBalance) && snapshot.From <= BusinessClock.Today && snapshot.To >= BusinessClock.Today,
            "dashboard snapshot shows the current period and the GL cash position");
        var integrity = await accounting.Integrity();
        check(integrity.Checks.All(x => x.Difference == 0) && integrity.UnbalancedEntries.Count == 0, "GL still reconciles to the operational ledgers after closing and reopening");
        var gl = await reports.GeneralLedger(new StatementFilter { From = activation, To = BusinessClock.Today }, "1", 1);
        check(gl.Sections.Count > 0 && gl.Sections.All(x => x.Code.StartsWith("1") && x.Closing == x.Opening + x.Rows.Sum(r => r.Debit - r.Credit)), "general ledger report runs each account from opening to closing balance");
    }

    // TASK-049 cross-month scenario with accounting activated: the statements hold afterwards.
    private static async Task CrossMonth(ApplicationDbContext db, IServiceProvider sp, IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        await sp.GetRequiredService<AccountingService>().Activate(new ActivationViewModel { Date = new DateOnly(2026, 8, 1), Confirm = true });
        await PlasticFactoryManagement.Tests.Integration.CrossMonthFactoryTests.Run(db, sp, provider, connection, (ok, name) => check(ok, "cross-month with periods: " + name), (a, name) => reject(a, "cross-month with periods: " + name));
        await Statements(db, sp, check, "cross-month scenario", new DateOnly(2026, 8, 1), BusinessClock.Today);
        var reports = sp.GetRequiredService<FinancialReportService>();
        var income = await reports.IncomeStatement(new StatementFilter { From = new DateOnly(2026, 8, 1), To = BusinessClock.Today }, "previous");
        var bs = await reports.BalanceSheet(BusinessClock.Today);
        check(income.NetProfit == bs.CurrentProfit && income.Sales.Total > 0 && income.CostOfSales.Total > 0, "cross-month: income statement net profit equals the balance sheet current profit");
        foreach (var m in new[] { 8, 9, 10 })
        {
            var period = await db.Set<FiscalPeriod>().AsNoTracking().SingleAsync(x => x.StartDate == new DateOnly(2026, m, 1));
            var monthly = await reports.IncomeStatement(new StatementFilter { PeriodId = period.Id }, "previous");
            check(monthly.CompareFrom == period.StartDate.AddMonths(-1) && monthly.CompareTo == period.StartDate.AddDays(-1), $"cross-month: period {period.Name} compares with the previous month");
        }
    }

    // Upgrade: a populated, activated TASK-051 database gets its fiscal years; downgrade refuses once closing happened.
    private static async Task Upgrade(IServiceProvider provider, string connection, Action<bool, string> check)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(new SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_FiscalUpgrade_" + Guid.NewGuid().ToString("N") }.ConnectionString);
        var migrator = db.GetService<IMigrator>();
        try
        {
            await migrator.MigrateAsync("20261208184558_AccountingGeneralLedger");
            await db.Database.ExecuteSqlRawAsync("UPDATE [AccountingSettings] SET [ActivatedOn] = '2025-07-15'");
            await migrator.MigrateAsync();
            var years = await db.Set<FiscalYear>().AsNoTracking().Include(x => x.Periods).OrderBy(x => x.StartDate).ToListAsync();
            check(years.Count > 0 && years[0].Name == "2025" && years.Last().StartDate.Year == BusinessClock.Today.Year && years.All(y => y.Periods.Count == 12 && y.Periods.All(p => p.Status == FiscalPeriodStatus.Open))
                && years[0].Periods.Single(p => p.Number == 2).EndDate == new DateOnly(2025, 2, 28),
                "TASK-052 upgrade: migration seeds the fiscal years of an activated database with open monthly periods");
            await migrator.MigrateAsync("20261208184558_AccountingGeneralLedger");
            check(!await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'FiscalYear'").AnyAsync(x => x > 0), "TASK-052 downgrade drops untouched generated years");
            await migrator.MigrateAsync();
            await db.Database.ExecuteSqlRawAsync("UPDATE [FiscalPeriod] SET [Status] = 2, [ClosedAt] = SYSUTCDATETIME() WHERE [Number] = 1");
            var refused = false;
            try { await migrator.MigrateAsync("20261208184558_AccountingGeneralLedger"); }
            catch (Exception e) when (e is SqlException { Number: 51062 } || e.InnerException is SqlException { Number: 51062 }) { refused = true; }
            check(refused && await db.Set<FiscalPeriod>().AnyAsync(x => x.Status == FiscalPeriodStatus.Closed), "TASK-052 downgrade refuses once periods were closed (no data lost)");
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private static void Authorization(Action<bool, string> check)
    {
        foreach (var controller in new[] { typeof(FiscalController), typeof(FinancialReportsController) })
            check(controller.GetCustomAttributes<AuthorizeAttribute>().Any(x => x.Policy == "Finance") && controller.GetCustomAttribute<AllowAnonymousAttribute>() == null
                && !controller.GetMethods().Any(m => m.GetCustomAttribute<AllowAnonymousAttribute>() != null), controller.Name + " requires the Finance policy (Employee blocked)");
        var adminOnly = typeof(FiscalController).GetMethods().Where(m => m.Name is "Lock" or "Unlock" or "Reopen" or "ReopenYear").ToList();
        check(adminOnly.Count == 4 && adminOnly.All(m => m.GetCustomAttributes<AuthorizeAttribute>().Any(a => a.Roles == "Admin")), "lock, unlock, reopen period and reopen year are Admin only");
        check(typeof(FiscalController).GetMethods().Where(m => m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpPostAttribute>() != null).All(m => m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.IgnoreAntiforgeryTokenAttribute>() == null),
            "fiscal mutations keep the global anti-forgery validation");
        check(typeof(HomeController).GetConstructors().Single().GetParameters().Any(p => p.ParameterType == typeof(FinancialReportService)), "dashboard reads the finance snapshot (rendered only for Admin/Owner)");
    }
}
