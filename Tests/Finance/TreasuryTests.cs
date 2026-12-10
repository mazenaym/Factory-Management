using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Finance;

// TASK-050: treasury accounts, cash movements, transfers and bank reconciliation.
public static class TreasuryTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var cs = new SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_Treasury_" + Guid.NewGuid().ToString("N") }.ConnectionString;
        db.Database.SetConnectionString(cs);
        try
        {
            await db.Database.MigrateAsync();
            await Movements(provider, db, sp, cs, check, reject);
            await Reconciliation(db, sp, check, reject);
            Authorization(provider, check);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
        await MigrationBackfill(provider, connection, check);
    }

    private static async Task Balanced(ApplicationDbContext db, Action<bool, string> check, string name)
    {
        db.ChangeTracker.Clear();
        var accounts = await db.Set<CashAccount>().AsNoTracking().ToListAsync();
        foreach (var a in accounts)
            check(a.CurrentBalance == await db.Set<CashTransaction>().Where(x => x.CashAccountId == a.Id).SumAsync(x => x.Amount), $"treasury balance cache equals movement ledger ({name}) {a.Name}");
    }

    private static async Task Movements(IServiceProvider provider, ApplicationDbContext db, IServiceProvider sp, string cs, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var treasury = sp.GetRequiredService<TreasuryService>();
        var ledger = sp.GetRequiredService<LedgerService>();
        var cheques = sp.GetRequiredService<ChequeService>();
        var accounts = await db.Set<CashAccount>().AsNoTracking().ToListAsync();
        check(accounts.Count == 2 && accounts.Single(x => x.IsDefaultForCash).Name == TreasuryService.CashDefaultName && accounts.Single(x => x.IsDefaultForBank).Name == TreasuryService.BankDefaultName
            && accounts.All(x => x.AllowNegative && x.CurrentBalance == 0), "migration creates default cash and bank accounts that allow negative and invent no opening balance");
        var cash = accounts.Single(x => x.IsDefaultForCash).Id;
        var bank = accounts.Single(x => x.IsDefaultForBank).Id;
        var customer = new Party { Name = "Treasury customer", Kind = PartyKind.Customer };
        var supplier = new Party { Name = "Treasury supplier", Kind = PartyKind.Supplier };
        var category = new ExpenseCategory { Name = "Treasury category" };
        var worker = new Worker { Name = "Treasury worker", StartDate = new DateOnly(2026, 1, 1), WeeklyWage = 600 };
        db.AddRange(customer, supplier, category, worker);
        await db.SaveChangesAsync();
        var date = BusinessClock.Today.AddDays(-20);
        Task<int> Count(System.Linq.Expressions.Expression<Func<CashTransaction, bool>> filter) => db.Set<CashTransaction>().CountAsync(filter);

        var receipt = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 1000, Method = PaymentMethod.Cash });
        var receiptMove = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.PaymentId == receipt);
        check(receiptMove.CashAccountId == cash && receiptMove.Amount == 1000 && receiptMove.Kind == CashTransactionKind.CustomerReceipt
            && (await db.Set<PartyPayment>().FindAsync(receipt))!.CashAccountId == cash, "customer receipt creates exactly one incoming movement on the default cash account");
        var supplierPaid = await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 300, Method = PaymentMethod.BankTransfer });
        var supplierMove = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.PaymentId == supplierPaid);
        check(supplierMove.CashAccountId == bank && supplierMove.Amount == -300 && supplierMove.Kind == CashTransactionKind.SupplierPayment, "supplier bank transfer creates exactly one outgoing movement on the default bank");
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 5, Method = PaymentMethod.Cash, CashAccountId = bank }), "cash payment cannot be posted to a bank account");
        var chosen = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 70, Method = PaymentMethod.Other, CashAccountId = bank });
        check(await db.Set<CashTransaction>().Where(x => x.PaymentId == chosen).Select(x => x.CashAccountId).SingleAsync() == bank, "payment uses the chosen account");

        // Cheques: only cashing moves money.
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 250, Date = date, DueDate = date, Reference = "TRS-1", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = supplier.Id, Amount = 90, Date = date, DueDate = date, Reference = "TRS-2", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 40, Date = date, DueDate = date, Reference = "TRS-3", Bank = "B" });
        var ch = await db.Set<Cheque>().AsNoTracking().Where(x => x.Number.StartsWith("TRS-")).OrderBy(x => x.Number).ToListAsync();
        var before = await Count(x => true);
        await cheques.ChangeStatus(ch[1].Id, ChequeStatus.Returned);
        await cheques.ChangeStatus(ch[2].Id, ChequeStatus.Cancelled);
        check(await Count(x => true) == before && await Count(x => x.ChequeId != null) == 0, "pending, returned and cancelled cheques create no cash movement");
        await cheques.ChangeStatus(ch[0].Id, ChequeStatus.Cashed, cash);
        var chequeMoves = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.ChequeId == ch[0].Id).ToListAsync();
        check(chequeMoves.Count == 1 && chequeMoves[0].Kind == CashTransactionKind.ChequeCashed && chequeMoves[0].Amount == 250 && chequeMoves[0].CashAccountId == cash
            && chequeMoves[0].PaymentId == (await db.Set<Cheque>().AsNoTracking().SingleAsync(x => x.Id == ch[0].Id)).PaymentId, "cashed cheque creates one movement in the chosen account with its payment");
        await reject(() => cheques.ChangeStatus(ch[0].Id, ChequeStatus.Cashed, cash), "cheque cannot be cashed twice");

        // Expense and its reversal.
        var expenseId = await sp.GetRequiredService<ExpenseService>().Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = date, CategoryId = category.Id, Name = "Treasury expense", Amount = 45, Method = PaymentMethod.BankTransfer });
        var expenseMove = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ExpenseId == expenseId);
        check(expenseMove.Amount == -45 && expenseMove.CashAccountId == bank && expenseMove.Kind == CashTransactionKind.ExpensePayment
            && (await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == expenseId)).PaidFromAccountId == bank, "paid expense creates one movement from its account");
        var expense = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == expenseId);
        await sp.GetRequiredService<FinancialCorrectionService>().Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = expenseId, Version = Convert.ToBase64String(expense.Version), Date = BusinessClock.Today, Reason = "wrong" });
        var expenseReversal = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ExpenseId == expenseId && x.Kind == CashTransactionKind.Reversal);
        check(expenseReversal.Amount == 45 && expenseReversal.ReversalOfTransactionId == expenseMove.Id && await Count(x => x.Id == expenseMove.Id) == 1, "expense reversal keeps the original and adds a linked reversal");

        // Worker advance and payroll payment.
        var advanceForm = new CreateAdvanceViewModel { WorkerId = worker.Id, Date = date, Amount = 20, Notes = "t" };
        await sp.GetRequiredService<WorkerAdvanceService>().Create(advanceForm);
        var advanceMoves = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.WorkerAdvanceId != null && x.WorkerAdvance!.WorkerId == worker.Id).ToListAsync();
        check(advanceMoves.Count == 1 && advanceMoves[0].Amount == -20 && advanceMoves[0].Kind == CashTransactionKind.AdvancePayment && advanceMoves[0].CashAccountId == cash, "worker advance creates one movement from the default cash account");
        var payrolls = sp.GetRequiredService<PayrollService>();
        var start = new DateOnly(2026, 1, 5);
        var payrollId = await payrolls.GeneratePeriod(start, start.AddDays(6));
        var line = await db.Set<PayrollLine>().AsNoTracking().SingleAsync(x => x.PayrollId == payrollId && x.WorkerId == worker.Id);
        await payrolls.Adjust(line.Id, 150, "bonus");
        await payrolls.FinalizePayroll(payrollId);
        await reject(() => payrolls.MarkPaid(payrollId, int.MaxValue), "payroll payment needs a valid account");
        await payrolls.MarkPaid(payrollId, bank);
        db.ChangeTracker.Clear();
        var net = await db.Set<PayrollLine>().Where(x => x.PayrollId == payrollId).SumAsync(x => x.Net);
        var salary = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.PayrollId == payrollId).ToListAsync();
        check(net > 0 && salary.Count == 1 && salary[0].Amount == -net && salary[0].Kind == CashTransactionKind.SalaryPayment && salary[0].CashAccountId == bank
            && (await db.Set<Models.Workers.Payroll>().FindAsync(payrollId))!.PaidFromAccountId == bank, "marking payroll paid creates one salary movement from the chosen account");

        // Cancellation: reversal, never deletion.
        await ledger.CancelPayment(receipt, "duplicate");
        var receiptMoves = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.PaymentId == receipt).OrderBy(x => x.Id).ToListAsync();
        check(receiptMoves.Count == 2 && receiptMoves[1].Kind == CashTransactionKind.Reversal && receiptMoves[1].Amount == -1000 && receiptMoves[1].ReversalOfTransactionId == receiptMoves[0].Id, "cancelled payment creates a linked reversal movement");
        await Balanced(db, check, "after money events");
        var everyMoney = await db.Set<PartyPayment>().CountAsync() == await Count(x => x.PaymentId != null && x.Kind != CashTransactionKind.Reversal);
        check(everyMoney, "every payment has exactly one original movement");

        // Overdraft rule and opening balances.
        var strictId = await treasury.Save(new CashAccountFormViewModel { Name = "Strict bank", Type = CashAccountType.Bank, BankName = "NBE", AccountReference = "****1234" });
        await reject(() => treasury.Save(new CashAccountFormViewModel { Name = "Leaky", Type = CashAccountType.Bank, AccountReference = "1234567890123" }), "full account number is refused");
        await reject(() => treasury.Save(new CashAccountFormViewModel { Name = "Strict bank", Type = CashAccountType.Cash }), "account names are unique");
        await reject(() => treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = strictId, ToAccountId = cash, Amount = 1 }), "overdraft rejected on account without negative balance");
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = strictId, Date = date.AddDays(-30), Amount = 100 });
        await reject(() => treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = strictId, Date = date.AddDays(-40), Amount = 5 }), "only one opening balance per account");
        await reject(() => treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = cash, Date = date.AddDays(1), Amount = 5 }), "opening must be dated before the first movement");
        await reject(() => treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = strictId, ToAccountId = cash, Amount = 150 }), "transfer larger than balance rejected");
        await reject(() => treasury.SetActive(strictId, false), "cannot deactivate account with non-zero balance");
        await reject(() => treasury.SetActive(cash, false), "cannot deactivate default account");

        // Concurrent withdrawals on 100: only one 70 succeeds.
        async Task<bool> Withdraw()
        {
            using var other = provider.CreateScope();
            other.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(cs);
            try { await other.ServiceProvider.GetRequiredService<TreasuryService>().Transfer(new CreateTransferViewModel { Date = date, FromAccountId = strictId, ToAccountId = cash, Amount = 70 }); return true; }
            catch (BusinessException) { return false; }
        }
        var raced = await Task.WhenAll(Withdraw(), Withdraw());
        db.ChangeTracker.Clear();
        check(raced.Count(x => x) == 1 && (await db.Set<CashAccount>().FindAsync(strictId))!.CurrentBalance == 30, "concurrent withdrawals cannot overdraw a strict account");

        // Transfer atomicity, idempotency, cancellation.
        var form = new CreateTransferViewModel { Date = date, FromAccountId = cash, ToAccountId = strictId, Amount = 25, Reference = "slip" };
        var transferId = await treasury.Transfer(form);
        check(await treasury.Transfer(form) == transferId && await db.Set<CashTransfer>().CountAsync(x => x.RequestKey == form.RequestKey) == 1, "transfer replay with the same RequestKey returns the original");
        var legs = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.TransferId == transferId).ToListAsync();
        var transfer = await db.Set<CashTransfer>().AsNoTracking().SingleAsync(x => x.Id == transferId);
        check(legs.Count == 2 && legs.Sum(x => x.Amount) == 0 && legs.Single(x => x.Kind == CashTransactionKind.TransferOut).CashAccountId == cash
            && legs.Single(x => x.Kind == CashTransactionKind.TransferIn).CashAccountId == strictId && transfer.Number.StartsWith("TRN-"), "transfer posts TransferOut and TransferIn together with a TRN number");
        form.Amount = 26;
        await reject(() => treasury.Transfer(form), "transfer key reuse with changed payload rejected");
        await reject(() => treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = cash, ToAccountId = cash, Amount = 1 }), "transfer to same account rejected");
        var transfersBefore = await db.Set<CashTransfer>().CountAsync();
        var movesBefore = await Count(x => true);
        await reject(() => treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = strictId, ToAccountId = bank, Amount = 999 }), "failed transfer rejected");
        check(await db.Set<CashTransfer>().CountAsync() == transfersBefore && await Count(x => true) == movesBefore, "failed transfer leaves no partial movement");
        await treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = strictId, ToAccountId = cash, Amount = 55 });
        await reject(() => treasury.CancelTransfer(transferId, "x"), "cancelling transfer that would overdraw the receiving strict account is rejected");
        await treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = cash, ToAccountId = strictId, Amount = 100 });
        await treasury.CancelTransfer(transferId, "entered twice");
        var reversals = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.TransferId == transferId && x.Kind == CashTransactionKind.Reversal).ToListAsync();
        check(reversals.Count == 2 && reversals.Sum(x => x.Amount) == 0 && (await db.Set<CashTransfer>().AsNoTracking().SingleAsync(x => x.Id == transferId)).Cancelled, "cancelled transfer reverses both legs and keeps originals");
        await reject(() => treasury.CancelTransfer(transferId, "again"), "transfer cannot be cancelled twice");

        // Payment replay including the chosen account.
        var payForm = new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 11, Method = PaymentMethod.Cash, CashAccountId = cash };
        var paid = await ledger.Pay(payForm);
        check(await ledger.Pay(payForm) == paid && await Count(x => x.PaymentId == paid) == 1, "payment replay with RequestKey creates one movement");
        payForm.CashAccountId = null;
        await reject(() => ledger.Pay(payForm), "payment replay with a different account is rejected");

        // Random sequence including cancellations keeps the cache equal to the ledger.
        var random = new Random(50);
        var cancellable = new List<int>();
        for (var i = 0; i < 60; i++)
        {
            try
            {
                switch (random.Next(5))
                {
                    case 0: cancellable.Add(await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = random.Next(1, 500), Method = random.Next(2) == 0 ? PaymentMethod.Cash : PaymentMethod.BankTransfer })); break;
                    case 1: cancellable.Add(await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = random.Next(1, 500), Method = PaymentMethod.Cash })); break;
                    case 2: await treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = new[] { cash, bank, strictId }[random.Next(3)], ToAccountId = new[] { bank, strictId }[random.Next(2)], Amount = random.Next(1, 200) }); break;
                    case 3: if (cancellable.Count > 0) { var pick = cancellable[random.Next(cancellable.Count)]; cancellable.Remove(pick); await ledger.CancelPayment(pick, "random"); } break;
                    default:
                        var t = await db.Set<CashTransfer>().Where(x => !x.Cancelled).OrderBy(x => x.Id).Skip(random.Next(3)).Select(x => (int?)x.Id).FirstOrDefaultAsync();
                        if (t != null) await treasury.CancelTransfer(t.Value, "random");
                        break;
                }
            }
            catch (BusinessException) { db.ChangeTracker.Clear(); }
        }
        await Balanced(db, check, "after random sequence");
        check((await db.Set<CashAccount>().FindAsync(strictId))!.CurrentBalance >= 0, "strict account never negative after random sequence");
        var statement = await treasury.Statement(cash, date.AddDays(-60), BusinessClock.Today);
        check(statement!.ClosingBalance == (await db.Set<CashAccount>().FindAsync(cash))!.CurrentBalance && statement.Rows.LastOrDefault()?.Balance == statement.ClosingBalance
            && statement.OpeningBalance + statement.TotalIn - statement.TotalOut == statement.ClosingBalance, "statement running and closing balances agree with the account");
        var daily = await treasury.Daily(date);
        check(daily.TotalIn - daily.TotalOut == await db.Set<CashTransaction>().Where(x => x.Date == date).SumAsync(x => x.Amount), "daily cash summary nets to the day's movements");
    }

    private static async Task Reconciliation(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var treasury = sp.GetRequiredService<TreasuryService>();
        var ledger = sp.GetRequiredService<LedgerService>();
        var recs = sp.GetRequiredService<BankReconciliationService>();
        var today = BusinessClock.Today;
        var bankId = await treasury.Save(new CashAccountFormViewModel { Name = "Reconciled bank", Type = CashAccountType.Bank, AllowNegative = true });
        var party = await db.Parties.Where(x => x.Kind == PartyKind.Customer).Select(x => x.Id).FirstAsync();
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = bankId, Date = today.AddDays(-10), Amount = 1000 });
        await ledger.Pay(new RecordPaymentViewModel { PartyId = party, Date = today.AddDays(-5), Amount = 200, Method = PaymentMethod.BankTransfer, CashAccountId = bankId });
        var outgoing = await ledger.Pay(new RecordPaymentViewModel { PartyId = await db.Parties.Where(x => x.Kind == PartyKind.Supplier).Select(x => x.Id).FirstAsync(), Date = today.AddDays(-4), Amount = 50, Method = PaymentMethod.BankTransfer, CashAccountId = bankId });
        var defaultCash = (await db.Set<CashAccount>().SingleAsync(x => x.IsDefaultForCash)).Id;
        await reject(() => recs.Start(new StartReconciliationViewModel { CashAccountId = defaultCash, StatementDate = today, StatementEndingBalance = 0 }), "reconciliation is for bank accounts only");
        var id = await recs.Start(new StartReconciliationViewModel { CashAccountId = bankId, StatementDate = today.AddDays(-2), StatementEndingBalance = 1150 });
        await reject(() => recs.Start(new StartReconciliationViewModel { CashAccountId = bankId, StatementDate = today.AddDays(-1), StatementEndingBalance = 1 }), "only one draft reconciliation per account");
        var model = await recs.Get(id);
        check(model!.BookBalance == 1150 && model.ClearedBalance == 0 && model.Difference == 1150 && model.Uncleared.Count == 3, "draft shows book, cleared, statement balance and difference");
        foreach (var item in model.Items.Where(x => x.Amount != -50)) await recs.SetCleared(id, item.Id, true);
        model = await recs.Get(id);
        check(model!.ClearedBalance == 1200 && model.Difference == -50, "clearing items updates cleared balance and difference");
        await reject(() => recs.Finalize(id, null), "cannot finalize with a difference and no reason");
        var outgoingMove = await db.Set<CashTransaction>().Where(x => x.PaymentId == outgoing).Select(x => x.Id).SingleAsync();
        await recs.SetCleared(id, outgoingMove, true);
        await recs.SetCleared(id, outgoingMove, false);
        await recs.SetCleared(id, outgoingMove, true);
        check((await recs.Get(id))!.Difference == 0, "difference is zero when cleared items match the statement");
        await recs.Finalize(id, null);
        await reject(() => recs.SetCleared(id, outgoingMove, false), "finalized reconciliation locks cleared movements");
        await reject(() => recs.Start(new StartReconciliationViewModel { CashAccountId = bankId, StatementDate = today.AddDays(-3), StatementEndingBalance = 0 }), "new statement must be after the last finalized one");

        // A cleared, locked payment cancelled later: its reversal is a new uncleared item. A payment and its reversal that
        // never reached the bank are cleared together.
        await ledger.CancelPayment(outgoing, "bounced");
        var late = await ledger.Pay(new RecordPaymentViewModel { PartyId = party, Date = today, Amount = 80, Method = PaymentMethod.BankTransfer, CashAccountId = bankId });
        await ledger.CancelPayment(late, "never deposited");
        var second = await recs.Start(new StartReconciliationViewModel { CashAccountId = bankId, StatementDate = today, StatementEndingBalance = 1190 });
        model = await recs.Get(second);
        check(model!.ClearedBalance == 1150 && model.Uncleared.Count == 3 && model.Uncleared.All(x => x.PairId != null), "cancelled items appear as uncleared reversal pairs; earlier finalized items stay cleared");
        var lateMove = await db.Set<CashTransaction>().Where(x => x.PaymentId == late && x.Kind != CashTransactionKind.Reversal).Select(x => x.Id).SingleAsync();
        await recs.ClearPair(second, lateMove);
        var reversalOfOutgoing = await db.Set<CashTransaction>().Where(x => x.PaymentId == outgoing && x.Kind == CashTransactionKind.Reversal).Select(x => x.Id).SingleAsync();
        await recs.SetCleared(second, reversalOfOutgoing, true);
        model = await recs.Get(second);
        check(model!.ClearedBalance == 1200 && model.Difference == -10 && model.Uncleared.Count == 0, "pair clearing nets to zero and the reversal of a locked item is cleared on its own");
        await recs.Finalize(second, "bank fee pending");
        var finalized = await db.Set<BankReconciliation>().AsNoTracking().SingleAsync(x => x.Id == second);
        check(finalized.Status == ReconciliationStatus.Finalized && finalized.FinalDifference == -10 && finalized.DifferenceReason == "bank fee pending" && finalized.FinalizedAt != null, "finalize with written reason records the difference");
        check((await recs.History(bankId)).Count == 2, "reconciliation history lists both statements");
        await reject(() => recs.Start(new StartReconciliationViewModel { CashAccountId = bankId, StatementDate = today, StatementEndingBalance = 0 }), "no new statement on the same date as the last finalized reconciliation");
        await Balanced(db, check, "after reconciliation");
    }

    private static void Authorization(IServiceProvider provider, Action<bool, string> check)
    {
        foreach (var controller in new[] { typeof(TreasuryController), typeof(ReconciliationsController) })
        {
            var policy = controller.GetCustomAttributes<AuthorizeAttribute>().Select(x => x.Policy).ToList();
            var anonymous = controller.GetMethods().Any(m => m.GetCustomAttribute<AllowAnonymousAttribute>() != null) || controller.GetCustomAttribute<AllowAnonymousAttribute>() != null;
            check(policy.Contains("Finance") && !anonymous, controller.Name + " requires the Finance policy on every action");
        }
        var finance = provider.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync("Finance").GetAwaiter().GetResult();
        var roles = finance!.Requirements.OfType<RolesAuthorizationRequirement>().SelectMany(x => x.AllowedRoles).ToList();
        check(roles.Contains("Admin") && roles.Contains("Owner") && !roles.Contains("Employee"), "Employee cannot open treasury or reconciliation screens");
    }

    // Upgrade a populated pre-treasury database and check the backfill; downgrade refuses once real treasury data exists.
    private static async Task MigrationBackfill(IServiceProvider provider, string connection, Action<bool, string> check)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(new SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_TreasuryUpgrade_" + Guid.NewGuid().ToString("N") }.ConnectionString);
        var migrator = db.GetService<IMigrator>();
        const string previous = "20261023120627_PurchaseAdditionalExpenses";
        try
        {
            await migrator.MigrateAsync(previous);
            var date = new DateOnly(2026, 3, 1);
            var customer = await Insert(db, "Parties", new() { ["Name"] = "Legacy customer", ["Kind"] = 1, ["IsActive"] = true });
            var supplier = await Insert(db, "Parties", new() { ["Name"] = "Legacy supplier", ["Kind"] = 0, ["IsActive"] = true });
            await Insert(db, "Payment", new() { ["RequestKey"] = Guid.NewGuid(), ["PartyId"] = customer, ["Date"] = date, ["Amount"] = 500m, ["Method"] = 0 });
            await Insert(db, "Payment", new() { ["RequestKey"] = Guid.NewGuid(), ["PartyId"] = supplier, ["Date"] = date, ["Amount"] = 120m, ["Method"] = 1 });
            await Insert(db, "Payment", new() { ["RequestKey"] = Guid.NewGuid(), ["PartyId"] = customer, ["Date"] = date, ["Amount"] = 999m, ["Method"] = 0, ["Cancelled"] = true });
            var chequePayment = await Insert(db, "Payment", new() { ["RequestKey"] = Guid.NewGuid(), ["PartyId"] = customer, ["Date"] = date, ["Amount"] = 300m, ["Method"] = 3 });
            var cashed = await Insert(db, "Cheque", new() { ["Number"] = "LEG-1", ["Bank"] = "B", ["PartyId"] = customer, ["Amount"] = 300m, ["IssueDate"] = date, ["DueDate"] = date, ["Status"] = 1, ["PaymentId"] = chequePayment });
            await Insert(db, "Cheque", new() { ["Number"] = "LEG-2", ["Bank"] = "B", ["PartyId"] = customer, ["Amount"] = 77m, ["IssueDate"] = date, ["DueDate"] = date, ["Status"] = 0 });
            var category = await Insert(db, "ExpenseCategory", new() { ["Name"] = "Legacy category" });
            await Insert(db, "Expense", new() { ["Date"] = date, ["ExpenseCategoryId"] = category, ["Amount"] = 40m, ["Description"] = "Legacy expense", ["Method"] = 1 });
            var reversedExpense = await Insert(db, "Expense", new() { ["Date"] = date, ["ExpenseCategoryId"] = category, ["Amount"] = 15m, ["Description"] = "Reversed legacy expense", ["Method"] = 0 });
            await Insert(db, "FinancialCorrection", new() { ["Date"] = date, ["Amount"] = -15m, ["Reason"] = "legacy reversal", ["ExpenseId"] = reversedExpense });
            var worker = await Insert(db, "Worker", new() { ["Name"] = "Legacy worker", ["StartDate"] = date, ["WeeklyWage"] = 600m, ["IsActive"] = true });
            await Insert(db, "WorkerAdvance", new() { ["WorkerId"] = worker, ["Date"] = date, ["Amount"] = 25m });
            var payroll = await Insert(db, "Payroll", new() { ["Number"] = "PAY-LEG", ["Start"] = date, ["End"] = date.AddDays(6), ["WorkingDays"] = 6, ["Status"] = 2 });
            await Insert(db, "PayrollLine", new() { ["PayrollId"] = payroll, ["WorkerId"] = worker, ["Net"] = 310m, ["BaseWage"] = 310m });
            await Insert(db, "Payroll", new() { ["Number"] = "PAY-DRAFT", ["Start"] = date.AddDays(7), ["End"] = date.AddDays(13), ["WorkingDays"] = 6, ["Status"] = 1 });
            async Task<string> Evidence() => (await db.Database.SqlQueryRaw<string>("SELECT (SELECT Id,PartyId,Amount,Method,Cancelled,CONVERT(varchar(16),Version,2) AS Version FROM Payment ORDER BY Id FOR JSON PATH) + (SELECT Id,Amount,CONVERT(varchar(16),Version,2) AS Version FROM Expense ORDER BY Id FOR JSON PATH) AS [Value]").ToListAsync()).Single();
            var original = await Evidence();
            await migrator.MigrateAsync();
            var moves = await db.Set<CashTransaction>().AsNoTracking().ToListAsync();
            var accounts = await db.Set<CashAccount>().AsNoTracking().ToListAsync();
            var cash = accounts.Single(x => x.IsDefaultForCash).Id;
            var bank = accounts.Single(x => x.IsDefaultForBank).Id;
            check(moves.Count == 6 && moves.Count(x => x.PaymentId != null) == 3 && moves.Count(x => x.ExpenseId != null) == 1 && moves.Count(x => x.WorkerAdvanceId != null) == 1 && moves.Count(x => x.PayrollId != null) == 1,
                "backfill creates one movement per non-cancelled payment, cashed cheque, unreversed expense, advance and paid payroll");
            check(moves.Single(x => x.ChequeId == cashed).Kind == CashTransactionKind.ChequeCashed && moves.Single(x => x.ChequeId == cashed).CashAccountId == bank && moves.Single(x => x.ChequeId == cashed).Amount == 300,
                "backfilled cashed cheque goes to the bank; pending cheque has no movement");
            check(moves.Single(x => x.PaymentId != null && x.Amount == 500).CashAccountId == cash && moves.Single(x => x.Amount == -120).CashAccountId == bank && moves.Single(x => x.Amount == -120).Kind == CashTransactionKind.SupplierPayment
                && moves.Single(x => x.PayrollId == payroll).Amount == -310 && moves.Single(x => x.ExpenseId != null).CashAccountId == bank, "backfill picks the default account by method and the sign by direction");
            check(accounts.Single(x => x.Id == cash).CurrentBalance == 500 - 25 - 310 && accounts.Single(x => x.Id == bank).CurrentBalance == 300 - 120 - 40
                && accounts.All(a => a.CurrentBalance == moves.Where(x => x.CashAccountId == a.Id).Sum(x => x.Amount)) && !moves.Any(x => x.Kind == CashTransactionKind.Opening),
                "backfilled balances equal movement sums without an invented opening balance");
            check(original == await Evidence(), "upgrade leaves legacy payment and expense rows (including rowversion) untouched");
            await migrator.MigrateAsync(previous);
            check(original == await Evidence(), "downgrade with only backfilled treasury data is allowed and keeps legacy rows");
            await migrator.MigrateAsync();
            check(await db.Set<CashTransaction>().CountAsync() == 6, "re-upgrade rebuilds the same backfill");
            var services = scope.ServiceProvider;
            await services.GetRequiredService<TreasuryService>().AddOpening(new OpeningBalanceViewModel { CashAccountId = cash, Date = date.AddDays(-1), Amount = 1000 });
            try { await migrator.MigrateAsync(previous); throw new Exception("Expected treasury downgrade refusal"); }
            catch (SqlException ex) when (ex.Number == 51060)
            { check(await db.Set<CashTransaction>().CountAsync() == 7, "downgrade refuses to discard opening balances and other treasury data"); }
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    // Inserts a legacy row with only the columns that existed before treasury; other NOT NULL columns get neutral defaults.
    internal static async Task<int> Insert(ApplicationDbContext db, string table, Dictionary<string, object> values)
    {
        var columns = await db.Database.SqlQueryRaw<ColumnInfo>(@"SELECT c.name AS Name, t.name AS TypeName, c.is_nullable AS IsNullable, c.is_identity AS IsIdentity
            FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID({0})", table).ToListAsync();
        var now = new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        foreach (var c in columns.Where(c => !c.IsIdentity && !c.IsNullable && c.TypeName != "timestamp" && !values.ContainsKey(c.Name)))
            values[c.Name] = c.TypeName switch
            {
                "nvarchar" or "varchar" => c.Name.EndsWith("By") ? "legacy" : "",
                "bit" => false,
                "date" => new DateOnly(2026, 3, 1),
                "datetime2" or "datetime" => now,
                "uniqueidentifier" => Guid.NewGuid(),
                _ => 0
            };
        var names = values.Keys.ToList();
        var sql = $"INSERT INTO [{table}] ({string.Join(",", names.Select(n => "[" + n + "]"))}) OUTPUT INSERTED.[Id] AS [Value] VALUES ({string.Join(",", names.Select((_, i) => "{" + i + "}"))})";
        var args = values.Values.Select(v => v is DateOnly d ? (object)d.ToDateTime(TimeOnly.MinValue) : v).ToArray();
        return (await db.Database.SqlQueryRaw<int>(sql, args).ToListAsync()).Single();
    }

    private sealed class ColumnInfo
    {
        public string Name { get; set; } = "";
        public string TypeName { get; set; } = "";
        public bool IsNullable { get; set; }
        public bool IsIdentity { get; set; }
    }
}
