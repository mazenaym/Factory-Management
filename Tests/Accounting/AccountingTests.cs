using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Accounting;

// TASK-051: chart of accounts, automatic journal posting, cutover, manual entries and GL reconciliation.
public static class AccountingTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var checks = 0;
        void Check(bool ok, string name) { check(ok, "TASK-051 " + name); checks++; }
        async Task Reject(Func<Task> action, string name) { await reject(action, "TASK-051 " + name); checks++; }
        await Isolated(provider, connection, "Accounting", (db, sp, cs) => Scenario(db, sp, Check, Reject));
        await Isolated(provider, connection, "AccountingCrossMonth", (db, sp, cs) => CrossMonth(db, sp, provider, cs, Check, Reject));
        Authorization(provider, Check);
        Console.WriteLine($"TASK-051: {checks} accounting checks passed.");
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

    private static async Task<JournalEntry?> Entry(ApplicationDbContext db, JournalSourceType type, int id) =>
        await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleOrDefaultAsync(x => x.SourceType == type && x.SourceId == id);

    private static decimal Net(JournalEntry e, int account) => e.Lines.Where(x => x.AccountId == account).Sum(x => x.Debit - x.Credit);

    private static async Task<decimal> Gl(ApplicationDbContext db, int account) => await db.Set<JournalLine>().Where(x => x.AccountId == account).SumAsync(x => x.Debit - x.Credit);

    private static async Task Reconciled(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, string stage)
    {
        db.ChangeTracker.Clear();
        var integrity = await sp.GetRequiredService<AccountingService>().Integrity();
        foreach (var c in integrity.Checks)
            check(c.Difference == 0, $"reconciliation ({stage}): {c.Name} GL {c.Ledger} = operational {c.Operational}");
        check(integrity.UnbalancedEntries.Count == 0, $"every journal entry is balanced ({stage})");
        check(!await db.Set<JournalLine>().AnyAsync(x => (x.Debit > 0) == (x.Credit > 0)), $"every journal line has exactly one positive side ({stage})");
    }

    private static async Task Scenario(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var accounting = sp.GetRequiredService<AccountingService>();
        var journal = sp.GetRequiredService<JournalPostingService>();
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
        Task<int> Entries() => db.Set<JournalEntry>().CountAsync();

        // Seed: chart, mappings and cash GL accounts exist; accounting is not active.
        var s = await journal.Settings();
        var accounts = await db.Set<Account>().AsNoTracking().ToDictionaryAsync(x => x.Id);
        check(s.ActivatedOn == null && accounts.Count >= 50 && accounts.Values.Count(x => x.Code.Length == 1) == 6, "migration seeds the Arabic chart of accounts with accounting not activated");
        check(AccountingService.Fields.All(f => { var id = (int)typeof(AccountingSettings).GetProperty(f.Property)!.GetValue(s)!; return accounts[id].IsActive && accounts[id].IsPosting != f.Header && f.Types.Contains(accounts[id].Type); }),
            "every system mapping is pre-filled with an active account of the right type");
        var cashAccounts = await db.Set<CashAccount>().AsNoTracking().ToListAsync();
        check(cashAccounts.All(x => x.LinkedAccountId != null && accounts[x.LinkedAccountId.Value].ParentId == (x.Type == CashAccountType.Cash ? s.CashParentAccountId : s.BankParentAccountId)),
            "migration links every existing cash/bank account to its own GL account");
        var cash = cashAccounts.Single(x => x.IsDefaultForCash);
        var bank = cashAccounts.Single(x => x.IsDefaultForBank);

        var raw = new Item { Code = "GL-RAW", Name = "GL raw", Stage = MaterialStage.Mixed };
        var sorted = new Item { Code = "GL-SRT", Name = "GL sorted", Stage = MaterialStage.SortedRaw };
        var granulated = new Item { Code = "GL-GRN", Name = "GL granulated", Stage = MaterialStage.Granulated };
        var supplier = new Party { Name = "GL supplier", Kind = PartyKind.Supplier };
        var stage = new ProductionStage { Name = "GL stage" };
        var category = new ExpenseCategory { Name = "GL utilities" };
        var other = new ExpenseCategory { Name = "GL other" };
        var worker = new Worker { Name = "GL worker", StartDate = BusinessClock.Today.AddDays(-200), WeeklyWage = 600 };
        db.AddRange(raw, sorted, granulated, supplier, stage, category, other, worker);
        await db.SaveChangesAsync();
        var customerId = await sp.GetRequiredService<CustomerService>().Save(new EditCustomerViewModel { Name = "GL customer", OpeningBalance = 1000, StartDate = BusinessClock.Today.AddDays(-46) });

        // Pre-cutover operations: nothing is journaled.
        var b = BusinessClock.Today.AddDays(-45);
        var activation = BusinessClock.Today.AddDays(-30);
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = cash.Id, Date = b.AddDays(-1), Amount = 5000 });
        await opening.Create(new() { ItemId = raw.Id, Stage = raw.Stage, Quantity = 100, HistoricalCost = 300, Date = b });
        await purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = b.AddDays(1), Paid = 500, PaymentMethod = PaymentMethod.Cash, Lines = [new() { ItemId = raw.Id, Quantity = 1000, UnitPrice = 2 }] });
        var preSale = await sales.Create(new CreateSaleViewModel { CustomerId = customerId, Date = b.AddDays(2), Lines = [new() { ItemId = raw.Id, Quantity = 50, UnitPrice = 5 }] });
        await advances.Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = b.AddDays(3), Amount = 100 });
        var prePayment = await ledger.Pay(new RecordPaymentViewModel { PartyId = customerId, Date = b.AddDays(4), Amount = 200, Method = PaymentMethod.Cash });
        check(await Entries() == 0, "no journal entry is posted while accounting is not activated");

        // Cutover.
        var preview = await accounting.ActivationPreview(activation);
        check(preview.Lines.Count > 0 && preview.Lines.Sum(x => x.Debit) == preview.Lines.Sum(x => x.Credit), "activation preview is balanced");
        await reject(() => accounting.Activate(new ActivationViewModel { Date = b, Confirm = true }), "activation date cannot precede the latest recorded operation");
        await reject(() => accounting.Activate(new ActivationViewModel { Date = BusinessClock.Today.AddDays(1), Confirm = true }), "activation date cannot be in the future");
        var activationForm = new ActivationViewModel { Date = activation, Confirm = true };
        var openingId = await accounting.Activate(activationForm);
        check(await accounting.Activate(activationForm) == openingId, "activation replay returns the same opening entry");
        await reject(() => accounting.Activate(new ActivationViewModel { Date = activation, Confirm = true }), "accounting cannot be activated twice");
        db.ChangeTracker.Clear();
        s = await journal.Settings();
        var openingEntry = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == openingId);
        check(s.ActivatedOn == activation && s.OpeningEntryId == openingId && openingEntry.SourceType == JournalSourceType.Opening && openingEntry.Date == activation, "activation stores the cutover date and its single opening entry");
        check(Net(openingEntry, s.InventoryAccountId) == await db.Batches.SumAsync(x => x.RemainingCost)
            && Net(openingEntry, s.ReceivablesAccountId) == await db.Set<LedgerEntry>().Where(x => x.PartyId == customerId).SumAsync(x => x.Amount)
            && -Net(openingEntry, s.PayablesAccountId) == await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount)
            && Net(openingEntry, s.EmployeeAdvancesAccountId) == 100
            && Net(openingEntry, cash.LinkedAccountId!.Value) == (await db.Set<CashAccount>().FindAsync(cash.Id))!.CurrentBalance,
            "opening entry carries inventory, customer, supplier, advance and cash balances");
        check(openingEntry.Lines.Where(x => x.AccountId == s.ReceivablesAccountId).All(x => x.PartyId == customerId), "opening receivable lines carry the party");
        check(openingEntry.Lines.Sum(x => x.Debit) == openingEntry.Lines.Sum(x => x.Credit) && openingEntry.Lines.Any(x => x.AccountId == s.OpeningEquityAccountId), "opening entry balances to opening equity");
        await Reconciled(db, sp, check, "after cutover");

        // Period before the cutover is closed for normal operations; opening-type events move to the cutover date.
        var before = await Entries();
        var docs = await db.Documents.CountAsync();
        await reject(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = activation.AddDays(-1), Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }), "operations dated before the cutover are rejected after activation");
        check(await Entries() == before && await db.Documents.CountAsync() == docs, "rejected back-dated posting leaves no document and no journal entry");
        var lateOpening = await opening.Create(new() { ItemId = sorted.Id, Stage = sorted.Stage, Quantity = 10, HistoricalCost = 40, Date = b });
        var lateOpeningEntry = await Entry(db, JournalSourceType.OpeningInventory, lateOpening);
        check(lateOpeningEntry != null && lateOpeningEntry.Date == activation && Net(lateOpeningEntry, s.InventoryAccountId) == 40 && Net(lateOpeningEntry, s.OpeningEquityAccountId) == -40, "late opening inventory posts to opening equity at the cutover date");

        // Purchase with payment at purchase time.
        var d = activation.AddDays(1);
        var purchaseForm = new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = d, Paid = 600, PaymentMethod = PaymentMethod.BankTransfer, Lines = [new() { ItemId = raw.Id, Quantity = 500, UnitPrice = 3 }] };
        var purchase = await purchases.Create(purchaseForm);
        var purchaseEntry = (await Entry(db, JournalSourceType.Purchase, purchase))!;
        check(Net(purchaseEntry, s.InventoryAccountId) == 1500 && Net(purchaseEntry, s.PayablesAccountId) == -1500 && purchaseEntry.Lines.Single(x => x.AccountId == s.PayablesAccountId).PartyId == supplier.Id,
            "purchase posts Dr inventory / Cr supplier payable with the party");
        var purchasePaymentId = await db.Set<PartyPayment>().Where(x => x.DocumentId == purchase).Select(x => x.Id).SingleAsync();
        var purchasePayment = (await Entry(db, JournalSourceType.Payment, purchasePaymentId))!;
        check(Net(purchasePayment, s.PayablesAccountId) == 600 && Net(purchasePayment, bank.LinkedAccountId!.Value) == -600, "payment at purchase time posts Dr payable / Cr bank");
        var count = await Entries();
        check(await purchases.Create(purchaseForm) == purchase && await Entries() == count, "idempotent purchase replay does not duplicate journal entries");
        await reject(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = d, Paid = 999, Lines = [new() { ItemId = raw.Id, Quantity = 1, UnitPrice = 1 }] }), "overpaid purchase is rejected");
        check(await Entries() == count && !await db.Set<JournalLine>().AnyAsync(x => x.JournalEntryId == 0), "rollback after the journal entry was built leaves no orphan entry");

        // Sale: revenue and COGS from the saved allocation costs.
        var sale = await sales.Create(new CreateSaleViewModel { CustomerId = customerId, Date = d.AddDays(1), Lines = [new() { ItemId = raw.Id, Quantity = 300, UnitPrice = 6 }] });
        var saleEntry = (await Entry(db, JournalSourceType.Sale, sale))!;
        var cogs = await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == sale).SumAsync(x => x.Cost);
        check(cogs > 0 && Net(saleEntry, s.ReceivablesAccountId) == 1800 && Net(saleEntry, s.SalesRevenueAccountId) == -1800 && Net(saleEntry, s.CogsAccountId) == cogs && Net(saleEntry, s.InventoryAccountId) == -cogs,
            "sale posts Dr receivable / Cr revenue and Dr COGS / Cr inventory at saved allocation cost");

        // Receipts, supplier payments and cheques.
        var receipt = await ledger.Pay(new RecordPaymentViewModel { PartyId = customerId, Date = d.AddDays(2), Amount = 700, Method = PaymentMethod.Cash });
        var receiptEntry = (await Entry(db, JournalSourceType.Payment, receipt))!;
        check(Net(receiptEntry, cash.LinkedAccountId!.Value) == 700 && Net(receiptEntry, s.ReceivablesAccountId) == -700, "customer receipt posts Dr cash / Cr receivable");
        var supplierPay = await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = d.AddDays(2), Amount = 150, Method = PaymentMethod.Cash });
        check(Net((await Entry(db, JournalSourceType.Payment, supplierPay))!, s.PayablesAccountId) == 150, "supplier payment on account posts Dr payable / Cr cash");
        var cheques = sp.GetRequiredService<ChequeService>();
        await cheques.Create(new CreateChequeViewModel { PartyId = customerId, Amount = 250, Date = d, DueDate = d, Reference = "GL-CHQ-1", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = customerId, Amount = 90, Date = d, DueDate = d, Reference = "GL-CHQ-2", Bank = "B" });
        var chq = await db.Set<Cheque>().AsNoTracking().Where(x => x.Number.StartsWith("GL-CHQ")).OrderBy(x => x.Number).ToListAsync();
        count = await Entries();
        await cheques.ChangeStatus(chq[1].Id, ChequeStatus.Returned);
        check(await Entries() == count, "pending and returned cheques post no journal entry");
        await cheques.ChangeStatus(chq[0].Id, ChequeStatus.Cashed, bank.Id);
        var chequeEntry = (await Entry(db, JournalSourceType.Cheque, chq[0].Id))!;
        check(Net(chequeEntry, bank.LinkedAccountId.Value) == 250 && Net(chequeEntry, s.ReceivablesAccountId) == -250, "cashed cheque posts like a receipt into the chosen bank");

        // Expenses by accounting treatment.
        var settingsForm = await accounting.SettingsForm();
        var utilities = accounts.Values.Single(x => x.Code == "6202").Id;
        settingsForm.CategoryAccounts[category.Id] = utilities;
        await accounting.SaveSettings(settingsForm);
        var periodExpense = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = d.AddDays(3), CategoryId = category.Id, Name = "GL electricity", Amount = 80, Method = PaymentMethod.Cash });
        var periodEntry = (await Entry(db, JournalSourceType.Expense, periodExpense))!;
        check(Net(periodEntry, utilities) == 80 && Net(periodEntry, cash.LinkedAccountId.Value) == -80, "period expense posts to the account mapped for its category");
        var defaultExpense = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = d.AddDays(3), CategoryId = other.Id, Name = "GL misc", Amount = 15, Method = PaymentMethod.Cash });
        check(Net((await Entry(db, JournalSourceType.Expense, defaultExpense))!, s.PeriodOperatingExpenseAccountId) == 15, "unmapped category uses the default operating expense account");
        var overhead = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.SharedProductionOverhead, Date = d.AddDays(3), CategoryId = other.Id, Name = "GL overhead", Amount = 40, Method = PaymentMethod.Cash });
        check(Net((await Entry(db, JournalSourceType.Expense, overhead))!, s.ProductionOverheadAccountId) == 40, "shared production overhead posts to unallocated production overhead");

        // Production direct cost: Dr inventory / Cr clearing, then the documented expense clears it (no double count).
        var production = await sp.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel { Date = d.AddDays(4), ProductionStageId = stage.Id, OtherDirectCost = 50,
            Inputs = [new() { ItemId = raw.Id, Quantity = 200 }], Lines = [new() { ItemId = granulated.Id, Quantity = 200 }] });
        var productionEntry = (await Entry(db, JournalSourceType.Production, production))!;
        check(Net(productionEntry, s.InventoryAccountId) == 50 && Net(productionEntry, s.DirectProductionClearingAccountId) == -50, "production moves value between batches; only its direct cost changes inventory (Cr clearing)");
        var direct = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.DirectProduction, Date = d.AddDays(5), CategoryId = other.Id, Name = "GL direct labour",
            Amount = 50, Method = PaymentMethod.Cash, DocumentId = production, Reference = "GL-DC-1", ConfirmIncludedInOperationCost = true });
        check(Net((await Entry(db, JournalSourceType.Expense, direct))!, s.DirectProductionClearingAccountId) == 50 && await Gl(db, s.DirectProductionClearingAccountId) == 0,
            "direct production expense clears the clearing account without touching inventory again");
        check(await Gl(db, s.InventoryAccountId) == await db.Batches.SumAsync(x => x.RemainingCost), "inventory GL equals SUM(RemainingCost) after direct cost and its expense");
        var sorting = await sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = d.AddDays(5), CostPerKg = 0.5m, WasteKg = 10, WasteReason = "dirt",
            Inputs = [new() { ItemId = raw.Id, Quantity = 100 }], Lines = [new() { ItemId = sorted.Id, Quantity = 90 }] });
        var sortingEntry = (await Entry(db, JournalSourceType.Sorting, sorting))!;
        var inputs = await db.Set<TransformationInput>().Where(x => x.DocumentId == sorting).SumAsync(x => x.Cost);
        check(Net(sortingEntry, s.InventoryAccountId) == 50 && sortingEntry.Lines.Single(x => x.AccountId == s.InventoryAccountId && x.Credit > 0).Credit == inputs
            && Net(sortingEntry, s.DirectProductionClearingAccountId) == -50, "sorting with discarded waste nets to the direct cost only");

        // Workers: advance, payroll accrual with advance deduction, payroll payment.
        await advances.Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = d.AddDays(5), Amount = 60 });
        var advanceId = await db.Set<WorkerAdvance>().Where(x => x.Amount == 60).Select(x => x.Id).SingleAsync();
        check(Net((await Entry(db, JournalSourceType.Advance, advanceId))!, s.EmployeeAdvancesAccountId) == 60, "worker advance posts Dr employee advances / Cr cash");
        var start = d.AddDays(6);
        for (var day = 0; day < 7; day++)
            db.Add(new Attendance { WorkerId = worker.Id, Date = start.AddDays(day), Status = AttendanceStatus.Present, DayFraction = 1 });
        await db.SaveChangesAsync();
        var payrollId = await payrolls.GeneratePeriod(start, start.AddDays(6));
        await payrolls.FinalizePayroll(payrollId);
        db.ChangeTracker.Clear();
        var lines = await db.Set<PayrollLine>().AsNoTracking().Where(x => x.PayrollId == payrollId).ToListAsync();
        var accrual = (await Entry(db, JournalSourceType.PayrollAccrual, payrollId))!;
        check(lines.Sum(x => x.AdvanceDeduction) == 160 && Net(accrual, s.EmployeeAdvancesAccountId) == -160 && Net(accrual, s.SalariesPayableAccountId) == -lines.Sum(x => x.Net)
            && Net(accrual, s.SalariesExpenseAccountId) + Net(accrual, s.OvertimeExpenseAccountId) == lines.Sum(x => x.Net + x.AdvanceDeduction), "finalized payroll accrues wages and recovers advance deductions");
        await Reconciled(db, sp, check, "finalized unpaid payroll");
        await payrolls.MarkPaid(payrollId, bank.Id);
        var paid = (await Entry(db, JournalSourceType.PayrollPayment, payrollId))!;
        check(Net(paid, s.SalariesPayableAccountId) == lines.Sum(x => x.Net) && Net(paid, bank.LinkedAccountId.Value) == -lines.Sum(x => x.Net), "paid payroll posts Dr wages payable / Cr bank");

        // Treasury: transfer and its cancellation, a new account with its own GL account and opening balance.
        var transfer = await treasury.Transfer(new CreateTransferViewModel { Date = d.AddDays(6), FromAccountId = cash.Id, ToAccountId = bank.Id, Amount = 100 });
        var transferEntry = (await Entry(db, JournalSourceType.Transfer, transfer))!;
        check(Net(transferEntry, bank.LinkedAccountId.Value) == 100 && Net(transferEntry, cash.LinkedAccountId.Value) == -100, "transfer posts Dr receiving / Cr paying account");
        await treasury.CancelTransfer(transfer, "wrong account");
        db.ChangeTracker.Clear();
        var transferReversal = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.ReversalOfEntryId == transferEntry.Id);
        check((await db.Set<JournalEntry>().FindAsync(transferEntry.Id))!.Status == JournalStatus.Reversed && transferReversal.SourceType == JournalSourceType.Reversal
            && transferReversal.OriginalSourceType == JournalSourceType.Transfer && Net(transferReversal, bank.LinkedAccountId.Value) == -100, "cancelled transfer creates a linked reversal and keeps the original");
        var newBank = await treasury.Save(new CashAccountFormViewModel { Name = "GL second bank", Type = CashAccountType.Bank });
        var newBankRow = await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == newBank);
        var newGl = await db.Set<Account>().AsNoTracking().SingleAsync(x => x.Id == newBankRow.LinkedAccountId);
        check(newGl.ParentId == s.BankParentAccountId && newGl.IsPosting && newGl.NameAr == "GL second bank" && newGl.Code.StartsWith(accounts[s.BankParentAccountId].Code), "a new bank account gets its own GL account automatically");
        var openingMove = await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = newBank, Date = b, Amount = 1000 });
        var cashOpening = (await Entry(db, JournalSourceType.CashOpening, openingMove))!;
        check(cashOpening.Date == activation && Net(cashOpening, newGl.Id) == 1000 && Net(cashOpening, s.OpeningEquityAccountId) == -1000, "late cash opening balance posts against opening equity at the cutover date");
        var newSupplier = await sp.GetRequiredService<SupplierService>().Save(new EditSupplierViewModel { Name = "GL late supplier", OpeningBalance = 300, StartDate = b });
        var partyOpening = (await Entry(db, JournalSourceType.PartyOpening, newSupplier))!;
        check(Net(partyOpening, s.PayablesAccountId) == -300 && partyOpening.Lines.Single(x => x.AccountId == s.PayablesAccountId).PartyId == newSupplier, "supplier created with an opening balance posts to payables");
        await Reconciled(db, sp, check, "after all event types");

        // Cancellations after the cutover reverse the linked entry; pre-cutover sources are reversed by the normal rule.
        await ledger.CancelPayment(receipt, "duplicate");
        db.ChangeTracker.Clear();
        check((await db.Set<JournalEntry>().FindAsync(receiptEntry.Id))!.Status == JournalStatus.Reversed && await db.Set<JournalEntry>().AnyAsync(x => x.ReversalOfEntryId == receiptEntry.Id), "cancelled payment reverses its entry");
        await cancel.Cancel(sale, "customer refused");
        check(await db.Set<JournalEntry>().AnyAsync(x => x.ReversalOfEntryId == saleEntry.Id), "cancelled sale reverses revenue and COGS");
        await cancel.Cancel(preSale, "pre-cutover sale cancelled");
        var preSaleReversal = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == JournalSourceType.Sale && x.SourceId == preSale);
        var preSaleCost = await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == preSale).SumAsync(x => x.Cost);
        check(preSaleReversal.ReversalOfEntryId == null && Net(preSaleReversal, s.SalesRevenueAccountId) == 250 && Net(preSaleReversal, s.ReceivablesAccountId) == -250
            && Net(preSaleReversal, s.InventoryAccountId) == preSaleCost && Net(preSaleReversal, s.CogsAccountId) == -preSaleCost, "cancelling a pre-cutover sale posts the reversal by the normal rule");
        await ledger.CancelPayment(prePayment, "pre-cutover payment cancelled");
        var prePaymentReversal = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == JournalSourceType.Payment && x.SourceId == prePayment);
        check(Net(prePaymentReversal, s.ReceivablesAccountId) == 200 && Net(prePaymentReversal, cash.LinkedAccountId.Value) == -200, "cancelling a pre-cutover payment reverses cash and receivable");
        var expenseRow = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == periodExpense);
        await corrections.Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = periodExpense, Version = Convert.ToBase64String(expenseRow.Version), Date = BusinessClock.Today, Reason = "wrong" });
        check(await db.Set<JournalEntry>().AnyAsync(x => x.ReversalOfEntryId == periodEntry.Id), "expense correction reverses the expense entry");
        await Reconciled(db, sp, check, "after cancellations");

        // Manual journal entries.
        var rent = accounts.Values.Single(x => x.Code == "6205").Id;
        var owner = accounts.Values.Single(x => x.Code == "3104").Id;
        ManualEntryViewModel Manual(decimal debit, decimal credit, int debitAccount = 0, string description = "GL owner paid rent") => new()
        { Date = BusinessClock.Today, Description = description, Lines = [new() { AccountId = debitAccount == 0 ? rent : debitAccount, Debit = debit }, new() { AccountId = owner, Credit = credit }] };
        await reject(() => accounting.Manual(Manual(100, 90)), "manual entry must balance");
        await reject(() => accounting.Manual(Manual(100, 100, s.ReceivablesAccountId)), "manual entry cannot touch control accounts");
        await reject(() => accounting.Manual(Manual(100, 100, accounts.Values.Single(x => x.Code == "62").Id)), "manual entry cannot use a header account");
        await reject(() => accounting.Manual(Manual(100, 100, description: " ")), "manual entry needs a description");
        await reject(() => accounting.Manual(Manual(100.001m, 100.001m)), "manual entry amounts have two decimals");
        var manualForm = Manual(100, 100);
        var manual = await accounting.Manual(manualForm);
        count = await Entries();
        check(await accounting.Manual(manualForm) == manual && await Entries() == count, "manual entry replay with the same request key does not duplicate");
        check(await Gl(db, rent) == 100, "manual entry posts to the chosen accounts");
        await reject(() => accounting.ReverseManual(new ReverseEntryViewModel { Id = purchaseEntry.Id, Reason = "no" }), "automatic entries cannot be reversed manually");
        await accounting.ReverseManual(new ReverseEntryViewModel { Id = manual, Reason = "posted twice" });
        check(await Gl(db, rent) == 0 && await db.Set<JournalEntry>().AnyAsync(x => x.ReversalOfEntryId == manual), "manual reversal posts a linked opposite entry");
        await reject(() => accounting.ReverseManual(new ReverseEntryViewModel { Id = manual, Reason = "again" }), "an entry cannot be reversed twice");

        // Chart rules.
        var arAccount = await accounting.AccountForm(s.ReceivablesAccountId);
        arAccount!.Type = AccountType.Expense;
        await reject(() => accounting.SaveAccount(arAccount), "system accounts cannot be retyped");
        await reject(() => accounting.SetAccountActive(s.InventoryAccountId, false), "mapped accounts cannot be deactivated");
        var child = await accounting.SaveAccount(new AccountFormViewModel { Code = "6208", NameAr = "GL fuel", Type = AccountType.Expense, ParentId = accounts.Values.Single(x => x.Code == "62").Id, IsPosting = true });
        await reject(() => accounting.SaveAccount(new AccountFormViewModel { Code = "6208", NameAr = "dup", Type = AccountType.Expense, ParentId = accounts.Values.Single(x => x.Code == "62").Id, IsPosting = true }), "account codes are unique");
        await reject(() => accounting.SaveAccount(new AccountFormViewModel { Code = "7208", NameAr = "bad", Type = AccountType.Expense, ParentId = accounts.Values.Single(x => x.Code == "62").Id, IsPosting = true }), "child code starts with the parent code");
        await accounting.SetAccountActive(child, false);
        check(!(await db.Set<Account>().AsNoTracking().SingleAsync(x => x.Id == child)).IsActive, "an unused account can be deactivated");
        var lockedForm = await accounting.SettingsForm();
        lockedForm.Mappings[nameof(AccountingSettings.InventoryAccountId)] = accounts.Values.Single(x => x.Code == "1107").Id;
        await reject(() => accounting.SaveSettings(lockedForm), "control mappings cannot change after activation");
        await reject(() => accounting.Deactivate(), "activation is one-way once entries exist beyond the opening entry");

        // Random mixed operations keep every reconciliation at zero.
        var random = new Random(51);
        for (var i = 0; i < 40; i++)
        {
            var date = BusinessClock.Today.AddDays(-random.Next(0, 10));
            switch (random.Next(6))
            {
                case 0: await purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = date, Paid = random.Next(0, 2) * 10, PaymentMethod = PaymentMethod.Cash, Lines = [new() { ItemId = raw.Id, Quantity = random.Next(5, 50), UnitPrice = 1.7m }] }); break;
                case 1:
                    if (await db.Batches.Where(x => x.ItemId == raw.Id && x.Date <= date).SumAsync(x => x.AvailableKg) >= 5)
                        await sales.Create(new CreateSaleViewModel { CustomerId = customerId, Date = date, Paid = 3, PaymentMethod = PaymentMethod.BankTransfer, Lines = [new() { ItemId = raw.Id, Quantity = 5, UnitPrice = 7.3m }] });
                    break;
                case 2: await ledger.Pay(new RecordPaymentViewModel { PartyId = random.Next(2) == 0 ? customerId : supplier.Id, Date = date, Amount = random.Next(1, 30), Method = PaymentMethod.Cash }); break;
                case 3: await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = random.Next(2) == 0 ? ExpenseAccountingTreatment.PeriodOperating : ExpenseAccountingTreatment.SharedProductionOverhead, Date = date, CategoryId = category.Id, Name = "GL random", Amount = random.Next(1, 20), Method = PaymentMethod.BankTransfer }); break;
                case 4: await treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = bank.Id, ToAccountId = newBank, Amount = random.Next(1, 20) }); break;
                default:
                    if (await db.Batches.Where(x => x.ItemId == raw.Id && x.Date <= date).SumAsync(x => x.AvailableKg) >= 7)
                        await sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = date, CostPerKg = 0.1234m, WasteKg = 1, WasteReason = "loss", Inputs = [new() { ItemId = raw.Id, Quantity = 7 }], Lines = [new() { ItemId = sorted.Id, Quantity = 6 }] });
                    break;
            }
        }
        await Reconciled(db, sp, check, "after random mixed operations");
        var debit = await db.Set<JournalLine>().SumAsync(x => x.Debit);
        check(debit > 0 && debit == await db.Set<JournalLine>().SumAsync(x => x.Credit), "total debits equal total credits");
        var ledgerView = await accounting.Ledger(s.InventoryAccountId, activation, BusinessClock.Today);
        check(ledgerView.ClosingBalance == await Gl(db, s.InventoryAccountId) && ledgerView.OpeningBalance == 0 && ledgerView.Rows.Count > 0, "general ledger statement runs from opening to closing balance");
        var list = await accounting.Journal(new JournalFilter { Source = JournalSourceType.Sale, PartyId = customerId });
        check(list.Rows.Count > 0 && list.Rows.All(x => x.SourceType == JournalSourceType.Sale || x.OriginalSourceType == JournalSourceType.Sale), "journal list filters by source and party");
    }

    // The TASK-049 cross-month scenario, run with accounting activated before it starts.
    private static async Task CrossMonth(ApplicationDbContext db, IServiceProvider sp, IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var accounting = sp.GetRequiredService<AccountingService>();
        // Empty database: activation without balances posts no opening entry and can be undone.
        await accounting.Activate(new ActivationViewModel { Date = new DateOnly(2026, 8, 1), Confirm = true });
        check((await accounting.ActivationPreview()).CanDeactivate && !await db.Set<JournalEntry>().AnyAsync(), "activation on an empty database posts no opening entry");
        await accounting.Deactivate();
        check((await sp.GetRequiredService<JournalPostingService>().Settings()).ActivatedOn == null, "activation without later entries can be undone");
        await accounting.Activate(new ActivationViewModel { Date = new DateOnly(2026, 8, 1), Confirm = true });
        await PlasticFactoryManagement.Tests.Integration.CrossMonthFactoryTests.Run(db, sp, provider, connection, (ok, name) => check(ok, "cross-month with GL: " + name), (a, name) => reject(a, "cross-month with GL: " + name));
        await Reconciled(db, sp, check, "after the cross-month scenario");
        check(await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Production) && await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Sale), "cross-month scenario was journaled");
    }

    private static void Authorization(IServiceProvider provider, Action<bool, string> check)
    {
        var controller = typeof(AccountingController);
        check(controller.GetCustomAttributes<AuthorizeAttribute>().Any(x => x.Policy == "Finance") && controller.GetCustomAttribute<AllowAnonymousAttribute>() == null
            && !controller.GetMethods().Any(m => m.GetCustomAttribute<AllowAnonymousAttribute>() != null), "accounting screens require the Finance policy (Employee blocked)");
        var adminOnly = controller.GetMethods().Where(m => m.Name is "Activation" or "Deactivate").ToList();
        check(adminOnly.Count == 3 && adminOnly.All(m => m.GetCustomAttributes<AuthorizeAttribute>().Any(a => a.Roles == "Admin")), "cutover screens are Admin only");
    }
}
