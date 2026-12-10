using System.Globalization;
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

// TASK-059: payment types (Vodafone Cash, InstaPay), service fees, the cheque portfolio, the central movements screen and the coverage audit.
public static class TreasuryTypesTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var checks = 0;
        void Check(bool ok, string name) { check(ok, "TASK-059 " + name); checks++; }
        async Task Reject(Func<Task> action, string name) { await reject(action, "TASK-059 " + name); checks++; }
        await Isolated(provider, connection, "TreasuryTypes", (db, sp, cs) => Types(provider, db, sp, cs, Check, Reject));
        await Isolated(provider, connection, "TreasuryTypesGl", (db, sp, cs) => Ledgered(db, sp, Check));
        Authorization(provider, Check);
        await Upgrade(provider, connection, Check);
        Console.WriteLine($"TASK-059: {checks} treasury payment-type checks passed.");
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

    private static async Task Balanced(ApplicationDbContext db, Action<bool, string> check, string stage)
    {
        db.ChangeTracker.Clear();
        foreach (var a in await db.Set<CashAccount>().AsNoTracking().ToListAsync())
            check(a.CurrentBalance == await db.Set<CashTransaction>().Where(x => x.CashAccountId == a.Id).SumAsync(x => x.Amount), $"CurrentBalance equals SUM(CashTransaction) for {a.Name} ({a.Type}) {stage}");
    }

    private static CashAccountFormViewModel Form(string name, CashAccountType type, bool negative = true) =>
        new() { Name = name, Type = type, AllowNegative = negative, AccountReference = type == CashAccountType.VodafoneCash ? "010****4567" : type == CashAccountType.InstaPay ? "shop@bank" : "" };

    // ------------------------------------------------------------------ 1. types, mapping, fees, cheques, movements, coverage (accounting not active)
    private static async Task Types(IServiceProvider provider, ApplicationDbContext db, IServiceProvider sp, string cs, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var treasury = sp.GetRequiredService<TreasuryService>();
        var reports = sp.GetRequiredService<TreasuryReportService>();
        var ledger = sp.GetRequiredService<LedgerService>();
        var cheques = sp.GetRequiredService<ChequeService>();
        var expenses = sp.GetRequiredService<ExpenseService>();
        var advances = sp.GetRequiredService<WorkerAdvanceService>();
        var journal = sp.GetRequiredService<JournalPostingService>();
        var cash = (await db.Set<CashAccount>().SingleAsync(x => x.IsDefaultForCash)).Id;
        var bank = (await db.Set<CashAccount>().SingleAsync(x => x.IsDefaultForBank)).Id;
        var customer = new Party { Name = "Types customer", Kind = PartyKind.Customer };
        var supplier = new Party { Name = "Types supplier", Kind = PartyKind.Supplier };
        var category = new ExpenseCategory { Name = "Types category" };
        var worker = new Worker { Name = "Types worker", StartDate = new DateOnly(2026, 1, 1), WeeklyWage = 600 };
        db.AddRange(customer, supplier, category, worker);
        await db.SaveChangesAsync();
        var date = BusinessClock.Today.AddDays(-10);

        // Method -> account type mapping (the single rule).
        check(TreasuryService.AccountTypesFor(PaymentMethod.Cash)!.SequenceEqual([CashAccountType.Cash]) && TreasuryService.AccountTypesFor(PaymentMethod.BankTransfer)!.SequenceEqual([CashAccountType.Bank])
            && TreasuryService.AccountTypesFor(PaymentMethod.VodafoneCash)!.SequenceEqual([CashAccountType.VodafoneCash]) && TreasuryService.AccountTypesFor(PaymentMethod.InstaPay)!.SequenceEqual([CashAccountType.InstaPay])
            && TreasuryService.AccountTypesFor(PaymentMethod.Other) == null && TreasuryService.AccountTypesFor(PaymentMethod.Cheque)!.SequenceEqual([CashAccountType.Bank, CashAccountType.Cash]), "method-to-account mapping for every payment method");
        check((int)PaymentMethod.Cash == 0 && (int)PaymentMethod.BankTransfer == 1 && (int)PaymentMethod.Other == 2 && (int)PaymentMethod.Cheque == 3 && (int)PaymentMethod.VodafoneCash == 4 && (int)PaymentMethod.InstaPay == 5
            && (int)CashAccountType.Cash == 1 && (int)CashAccountType.Bank == 2 && (int)CashAccountType.VodafoneCash == 3 && (int)CashAccountType.InstaPay == 4 && (int)CashTransactionKind.Fee == 13, "new enum values are appended and existing values never renumbered");
        check(Enum.GetValues<PaymentMethod>().All(m => m == PaymentMethod.Other || m == PaymentMethod.Cheque || TreasuryService.MethodFor(TreasuryService.TypeFor(m)!.Value) == m), "every account type maps back to its method");

        // Accounts: the first of a type becomes its default; masked references only.
        var voda = await treasury.Save(new CashAccountFormViewModel { Name = "Vodafone shop", Type = CashAccountType.VodafoneCash, ProviderName = "Vodafone", AccountReference = "010****4567", AllowNegative = true, FeePercent = 1, FixedFee = 2, DailyLimit = 100, MonthlyLimit = 5000 });
        var insta = await treasury.Save(new CashAccountFormViewModel { Name = "InstaPay shop", Type = CashAccountType.InstaPay, ProviderName = "CIB", AccountReference = "shop@cib", AllowNegative = true, FeePercent = 0.5m });
        var feeBank = await treasury.Save(new CashAccountFormViewModel { Name = "Fee bank", Type = CashAccountType.Bank, BankName = "NBE", AccountReference = "****9876", AllowNegative = true, FixedFee = 5 });
        var voda2 = await treasury.Save(Form("Vodafone second", CashAccountType.VodafoneCash));
        db.ChangeTracker.Clear();
        var vodaRow = await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == voda);
        check(vodaRow.IsDefaultForVodafoneCash && vodaRow.ProviderName == "Vodafone" && vodaRow.FeePercent == 1 && vodaRow.FixedFee == 2 && vodaRow.DailyLimit == 100 && !(await db.Set<CashAccount>().SingleAsync(x => x.Id == voda2)).IsDefault
            && (await db.Set<CashAccount>().SingleAsync(x => x.Id == insta)).IsDefaultForInstaPay, "the first account of each new type becomes its default and keeps provider, fee and limits");
        await reject(() => treasury.Save(new CashAccountFormViewModel { Name = "Leaky wallet", Type = CashAccountType.VodafoneCash, AccountReference = "01001234567" }), "a full phone number is refused (masked reference only)");
        await reject(() => treasury.Save(new CashAccountFormViewModel { Name = "Cash with fee", Type = CashAccountType.Cash, FixedFee = 1 }), "a cash account cannot carry a fee");
        await reject(() => treasury.Save(new CashAccountFormViewModel { Name = "Bad percent", Type = CashAccountType.InstaPay, FeePercent = 101 }), "a fee percent above 100 is refused");
        await reject(() => treasury.Save(new CashAccountFormViewModel { Name = "Bad limit", Type = CashAccountType.InstaPay, DailyLimit = -5 }), "a negative limit is refused");

        // Every method posts to the right type; a wrong-type account is refused; every type receives and pays money.
        var byMethod = new Dictionary<PaymentMethod, (int Account, CashAccountType Type)>
        { [PaymentMethod.Cash] = (cash, CashAccountType.Cash), [PaymentMethod.BankTransfer] = (bank, CashAccountType.Bank), [PaymentMethod.VodafoneCash] = (voda, CashAccountType.VodafoneCash), [PaymentMethod.InstaPay] = (insta, CashAccountType.InstaPay) };
        foreach (var (method, target) in byMethod)
        {
            var inId = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 400, Method = method });
            var outId = await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 100, Method = method });
            var moves = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.PaymentId == inId || x.PaymentId == outId).Include(x => x.CashAccount).ToListAsync();
            check(moves.Count == 2 && moves.All(x => x.CashAccountId == target.Account && x.CashAccount.Type == target.Type) && moves.Single(x => x.PaymentId == inId).Amount == 400 && moves.Single(x => x.PaymentId == outId).Amount == -100,
                $"{method} receives from a customer and pays a supplier through its {target.Type} default account");
            var expenseId = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = date, CategoryId = category.Id, Name = "Type expense " + method, Amount = 7, Method = method });
            check((await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ExpenseId == expenseId)).CashAccountId == target.Account, $"{method} expense is paid from its {target.Type} account");
            foreach (var wrong in byMethod.Where(x => x.Key != method))
                await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 1, Method = method, CashAccountId = wrong.Value.Account }), $"{method} cannot post to a {wrong.Value.Type} account");
        }
        var anyChoice = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 5, Method = PaymentMethod.Other, CashAccountId = insta });
        check((await db.Set<CashTransaction>().SingleAsync(x => x.PaymentId == anyChoice)).CashAccountId == insta, "the Other method accepts any active account");
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 5, Method = PaymentMethod.Cheque }), "a cheque never goes directly to an account");
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 5, Method = PaymentMethod.VodafoneCash, CashAccountId = voda2 + 999 }), "an unknown account is refused");
        await advances.Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = date, Amount = 30, PaidFromAccountId = voda });
        check((await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.WorkerAdvanceId != null && x.Kind == CashTransactionKind.AdvancePayment && x.CashAccountId == voda)).Amount == -30, "a worker advance can be paid from a Vodafone Cash wallet");
        await Balanced(db, check, "after every type received and paid");

        // Overdraft, idempotency and serialized posting on a new type.
        var strict = await treasury.Save(Form("Strict wallet", CashAccountType.VodafoneCash, negative: false));
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 50, Method = PaymentMethod.VodafoneCash, CashAccountId = strict }), "overdraft is refused on a wallet that does not allow negative");
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = strict, Date = date.AddDays(-5), Amount = 80 });
        var strictPay = new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 50, Method = PaymentMethod.VodafoneCash, CashAccountId = strict };
        var strictId = await ledger.Pay(strictPay);
        check(await ledger.Pay(strictPay) == strictId && await db.Set<CashTransaction>().CountAsync(x => x.PaymentId == strictId) == 1, "RequestKey replay on a wallet posts exactly one movement");
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 50, Method = PaymentMethod.VodafoneCash, CashAccountId = strict }), "the second 50 would overdraw the 30 left");
        async Task<bool> Race()
        {
            using var other = provider.CreateScope();
            other.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(cs);
            try { await other.ServiceProvider.GetRequiredService<LedgerService>().Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 20, Method = PaymentMethod.VodafoneCash, CashAccountId = strict }); return true; }
            catch (BusinessException) { return false; }
        }
        var raced = await Task.WhenAll(Race(), Race());
        db.ChangeTracker.Clear();
        check(raced.Count(x => x) == 1 && (await db.Set<CashAccount>().SingleAsync(x => x.Id == strict)).CurrentBalance == 10, "serialized posting: two concurrent 20 payments from a 30 wallet allow exactly one");

        // Fees: own movement linked to the parent, reversed with it.
        var beforeFee = (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == voda)).CurrentBalance;
        var feeForm = new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 1000, Method = PaymentMethod.VodafoneCash, CashAccountId = voda, ApplyFee = true };
        var feePayment = await ledger.Pay(feeForm);
        check(await ledger.Pay(feeForm) == feePayment, "fee payment replay with the same RequestKey returns the original");
        var parent = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.PaymentId == feePayment && x.Kind == CashTransactionKind.CustomerReceipt);
        var fee = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.PaymentId == feePayment && x.Kind == CashTransactionKind.Fee);
        check(fee.Amount == -12 && fee.ParentTransactionId == parent.Id && fee.CashAccountId == voda && parent.Amount == 1000 && TreasuryService.FeeFor(vodaRow, 1000) == 12
            && (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == voda)).CurrentBalance == beforeFee + 1000 - 12, "service fee (1% + 2) is its own Fee movement linked to the parent");
        check(await db.Set<CashTransaction>().CountAsync(x => x.PaymentId == feePayment) == 2, "a fee never adds a second primary movement");
        await ledger.CancelPayment(feePayment, "wrong amount");
        var feeReversal = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ReversalOfTransactionId == fee.Id);
        check(feeReversal.Amount == 12 && (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == voda)).CurrentBalance == beforeFee, "cancelling the parent reverses its fee");
        var noFee = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 100, Method = PaymentMethod.VodafoneCash, CashAccountId = voda });
        check(!await db.Set<CashTransaction>().AnyAsync(x => x.PaymentId == noFee && x.Kind == CashTransactionKind.Fee), "no fee is charged unless the box is ticked");
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 100, Method = PaymentMethod.Cash, ApplyFee = true }), "a cash account has no fee to apply");
        await reject(() => ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 100, Method = PaymentMethod.BankTransfer, ApplyFee = true }), "a bank account without a configured fee refuses the fee option");
        var expenseWithFee = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = date, CategoryId = category.Id, Name = "Fee expense", Amount = 200, Method = PaymentMethod.InstaPay, PaidFromAccountId = insta, ApplyFee = true });
        check((await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ExpenseId == expenseWithFee && x.Kind == CashTransactionKind.Fee)).Amount == -1, "InstaPay expense fee is 0.5%");
        var expenseRow = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == expenseWithFee);
        await sp.GetRequiredService<FinancialCorrectionService>().Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = expenseWithFee, Version = Convert.ToBase64String(expenseRow.Version), Date = BusinessClock.Today, Reason = "wrong" });
        check(await db.Set<CashTransaction>().CountAsync(x => x.ExpenseId == expenseWithFee && x.Kind == CashTransactionKind.Reversal) == 2, "reversing an expense reverses its fee too");
        await advances.Create(new CreateAdvanceViewModel { WorkerId = worker.Id, Date = date, Amount = 40, PaidFromAccountId = feeBank, ApplyFee = true });
        check(await db.Set<CashTransaction>().AnyAsync(x => x.WorkerAdvanceId != null && x.Kind == CashTransactionKind.Fee && x.Amount == -5 && x.CashAccountId == feeBank), "worker advance fee uses the bank's fixed fee");
        var payrolls = sp.GetRequiredService<PayrollService>();
        var start = new DateOnly(2026, 1, 5);
        for (var d = 0; d < 6; d++)
            db.Add(new Attendance { WorkerId = worker.Id, Date = start.AddDays(d), Status = AttendanceStatus.Present, DayFraction = 1 });
        await db.SaveChangesAsync();
        var payrollId = await payrolls.GeneratePeriod(start, start.AddDays(6));
        await payrolls.FinalizePayroll(payrollId);
        await payrolls.MarkPaid(payrollId, insta, true);
        db.ChangeTracker.Clear();
        check(await db.Set<CashTransaction>().CountAsync(x => x.PayrollId == payrollId && x.Kind == CashTransactionKind.SalaryPayment) == 1 && await db.Set<CashTransaction>().CountAsync(x => x.PayrollId == payrollId && x.Kind == CashTransactionKind.Fee) == 1,
            "payroll payment from InstaPay with a fee posts one salary movement and one fee");
        await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = BusinessClock.Today, Amount = 150, Method = PaymentMethod.VodafoneCash, CashAccountId = voda });
        await Balanced(db, check, "after fees and reversals");

        // Cheque lifecycle: nothing moves until cashing; Bank/Cash only; chosen date; optional fee; cheque number in the description.
        db.ChangeTracker.Clear();
        var snapshot = await db.Set<CashAccount>().AsNoTracking().OrderBy(x => x.Id).Select(x => x.CurrentBalance).ToListAsync();
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 600, Date = date, DueDate = BusinessClock.Today.AddDays(3), Reference = "T59-IN-1", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 300, Date = date, DueDate = BusinessClock.Today.AddDays(-2), Reference = "T59-IN-2", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = supplier.Id, Amount = 250, Date = date, DueDate = BusinessClock.Today.AddDays(1), Reference = "T59-OUT-1", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = supplier.Id, Amount = 80, Date = date, DueDate = BusinessClock.Today.AddDays(40), Reference = "T59-OUT-2", Bank = "B" });
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 70, Date = date, DueDate = BusinessClock.Today, Reference = "T59-IN-3", Bank = "B" });
        var portfolio = await cheques.Portfolio(new ChequeFilter(), treasury);
        db.ChangeTracker.Clear();
        check(snapshot.SequenceEqual(await db.Set<CashAccount>().AsNoTracking().OrderBy(x => x.Id).Select(x => x.CurrentBalance).ToListAsync()), "pending cheques and the portfolio never change an account balance");
        check(portfolio.Exposure.UnderCollection == 970 && portfolio.Exposure.UnderCollectionCount == 3 && portfolio.Exposure.Payable == 330 && portfolio.Exposure.PayableCount == 2 && portfolio.Exposure.PayableDue == 0,
            "treasury dashboard exposes cheques under collection (970) and payable (330) as informational totals");
        var pending = portfolio.ByStatus.Single(x => x.Status == ChequeStatus.Pending);
        check(pending.Count == 5 && pending.Incoming == 970 && pending.Outgoing == 330 && portfolio.TotalRows == 5 && portfolio.Rows.Count(x => x.Overdue) == 1 && portfolio.Rows.Single(x => x.Overdue).Number == "T59-IN-2"
            && portfolio.ByWeek.Any(x => x.Label == "متأخر" && x.Incoming == 300) && portfolio.ByMonth.Sum(x => x.Incoming + x.Outgoing) == 1300, "portfolio totals by status / week / month and the overdue highlight");
        var outOnly = await cheques.Portfolio(new ChequeFilter { Direction = "out", Status = ChequeStatus.Pending }, treasury);
        check(outOnly.TotalRows == 2 && outOnly.Rows.All(x => !x.Incoming) && outOnly.ByStatus.Single(x => x.Status == ChequeStatus.Pending).Outgoing == 330, "portfolio filters by direction and status");
        var rows = await db.Set<Cheque>().AsNoTracking().Where(x => x.Number.StartsWith("T59-")).ToListAsync();
        var in1 = rows.Single(x => x.Number == "T59-IN-1"); var in2 = rows.Single(x => x.Number == "T59-IN-2"); var in3 = rows.Single(x => x.Number == "T59-IN-3");
        var out1 = rows.Single(x => x.Number == "T59-OUT-1"); var out2 = rows.Single(x => x.Number == "T59-OUT-2");
        await reject(() => cheques.ChangeStatus(in1.Id, ChequeStatus.Cashed, voda), "a cheque cannot be cashed into a wallet");
        await reject(() => cheques.ChangeStatus(in1.Id, ChequeStatus.Cashed, insta), "a cheque cannot be cashed into InstaPay");
        await reject(() => cheques.ChangeStatus(in1.Id, ChequeStatus.Cashed, bank, BusinessClock.Today.AddDays(1)), "a cheque cannot be cashed on a future date");
        await reject(() => cheques.ChangeStatus(in1.Id, ChequeStatus.Cashed, bank, date.AddDays(-1)), "a cheque cannot be cashed before its issue date");
        await reject(() => cheques.ChangeStatus(in1.Id, ChequeStatus.Returned, null, null, true), "fees apply only when cashing");
        await cheques.ChangeStatus(in1.Id, ChequeStatus.Cashed, feeBank, BusinessClock.Today.AddDays(-1), true);
        var cashedMoves = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.ChequeId == in1.Id).OrderBy(x => x.Id).ToListAsync();
        check(cashedMoves.Count == 2 && cashedMoves[0].Kind == CashTransactionKind.ChequeCashed && cashedMoves[0].Amount == 600 && cashedMoves[0].CashAccountId == feeBank && cashedMoves[0].Date == BusinessClock.Today.AddDays(-1)
            && cashedMoves[0].Description.Contains("T59-IN-1") && cashedMoves[1].Kind == CashTransactionKind.Fee && cashedMoves[1].Amount == -5, "cashing posts one movement (with the cheque number) on the chosen account and date, plus the optional fee");
        await cheques.ChangeStatus(out1.Id, ChequeStatus.Cashed, cash);
        var outMove = await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ChequeId == out1.Id);
        check(outMove.Amount == -250 && outMove.CashAccountId == cash && outMove.Description.Contains("T59-OUT-1"), "an issued cheque cashes out of a cash account");
        await cheques.ChangeStatus(in2.Id, ChequeStatus.Returned);
        await cheques.ChangeStatus(out2.Id, ChequeStatus.Cancelled);
        await cheques.ChangeStatus(in3.Id, ChequeStatus.Cashed);
        check((await db.Set<CashTransaction>().AsNoTracking().SingleAsync(x => x.ChequeId == in3.Id)).CashAccountId == bank, "a cheque cashed without a choice lands in the default bank");
        check(!await db.Set<CashTransaction>().AnyAsync(x => x.ChequeId == in2.Id || x.ChequeId == out2.Id), "returned and cancelled cheques create no movement");
        var after = await cheques.Portfolio(new ChequeFilter(), treasury);
        check(after.Exposure.UnderCollection == 0 && after.Exposure.Payable == 0 && after.ByStatus.Single(x => x.Status == ChequeStatus.Cashed).Count == 3, "cashing moves a cheque out of the informational totals");
        await Balanced(db, check, "after cheques");

        // Central movements: filters and totals over ALL matching rows, pages of 50.
        for (var i = 0; i < 60; i++)
            await ledger.Pay(new RecordPaymentViewModel { PartyId = i % 2 == 0 ? customer.Id : supplier.Id, Date = date.AddDays(i % 3), Amount = 10 + i, Method = new[] { PaymentMethod.Cash, PaymentMethod.VodafoneCash, PaymentMethod.InstaPay, PaymentMethod.BankTransfer }[i % 4], Reference = "bulk-" + i });
        db.ChangeTracker.Clear();
        var all = await reports.Movements(new MovementFilter());
        var allMoves = await db.Set<CashTransaction>().AsNoTracking().ToListAsync();
        check(all.TotalRows == allMoves.Count && all.Rows.Count == 50 && all.Pages == (allMoves.Count + 49) / 50 && all.TotalIn == allMoves.Where(x => x.Amount > 0).Sum(x => x.Amount) && all.TotalOut == -allMoves.Where(x => x.Amount < 0).Sum(x => x.Amount)
            && all.Net == allMoves.Sum(x => x.Amount), "movements screen: 50 rows per page, totals cover every row");
        var page2 = await reports.Movements(new MovementFilter { Page = 2 });
        check(page2.Rows.Count == Math.Min(50, allMoves.Count - 50) && !page2.Rows.Select(x => x.Id).Intersect(all.Rows.Select(x => x.Id)).Any() && page2.TotalIn == all.TotalIn, "page 2 shows other rows with the same totals");
        var vodaOnly = await reports.Movements(new MovementFilter { Type = CashAccountType.VodafoneCash });
        var vodaMoves = allMoves.Where(x => x.CashAccountId == voda || x.CashAccountId == voda2 || x.CashAccountId == strict).ToList();
        check(vodaOnly.TotalRows == vodaMoves.Count && vodaOnly.ByType.Count == 1 && vodaOnly.TotalIn == vodaMoves.Where(x => x.Amount > 0).Sum(x => x.Amount), "filter by account type");
        var outFeeKind = await reports.Movements(new MovementFilter { Kind = CashTransactionKind.Fee, Direction = "out" });
        check(outFeeKind.TotalRows == allMoves.Count(x => x.Kind == CashTransactionKind.Fee) && outFeeKind.Rows.All(x => x.Out > 0 && x.Kind == CashTransactionKind.Fee), "filter by kind and direction");
        var instaMethod = await reports.Movements(new MovementFilter { Method = PaymentMethod.InstaPay });
        check(instaMethod.TotalRows > 0 && instaMethod.Rows.All(x => x.Method == PaymentMethod.InstaPay), "filter by payment method");
        var chequeMethod = await reports.Movements(new MovementFilter { Method = PaymentMethod.Cheque });
        check(chequeMethod.TotalRows == allMoves.Count(x => x.ChequeId != null) && chequeMethod.TotalRows >= 4, "the cheque method lists cashed cheques and their fees");
        var party = await reports.Movements(new MovementFilter { PartyId = supplier.Id, Direction = "out" });
        check(party.TotalRows > 0 && party.Rows.All(x => x.Party == "Types supplier"), "filter by party");
        var range = await reports.Movements(new MovementFilter { MinAmount = 60, MaxAmount = 65, Kind = CashTransactionKind.CustomerReceipt });
        check(range.Rows.Count > 0 && range.Rows.All(x => x.In is >= 60 and <= 65), "filter by amount range");
        var text = await reports.Movements(new MovementFilter { Q = "bulk-7" });
        check(text.TotalRows == 1, "free-text search on the payment reference");
        var chequeText = await reports.Movements(new MovementFilter { Q = "T59-IN-1" });
        check(chequeText.TotalRows >= 1 && chequeText.Rows.Any(x => x.Kind == CashTransactionKind.ChequeCashed), "free-text search on the cheque number");
        var dated = await reports.Movements(new MovementFilter { From = date.AddDays(1), To = date.AddDays(1) });
        check(dated.TotalRows == allMoves.Count(x => x.Date == date.AddDays(1)) && dated.Rows.All(x => x.Date == date.AddDays(1)), "filter by date range");
        check(all.Rows.Where(x => x.Kind is CashTransactionKind.CustomerReceipt or CashTransactionKind.SupplierPayment).All(x => x.SourceUrl != null) && (await reports.Movements(new MovementFilter { Kind = CashTransactionKind.Reversal })).Rows.All(x => x.SourceUrl != null),
            "every payment row links to its source document");
        var exported = await reports.Movements(new MovementFilter { Type = CashAccountType.InstaPay }, allRows: true);
        check(exported.Rows.Count == exported.TotalRows, "export reads all matching rows, not one page");

        // Daily summary and balances by type.
        var daily = await treasury.Daily(date);
        check(daily.Types.Select(x => x.Type).Distinct().Count() >= 3 && daily.Types.Sum(x => x.In) == daily.TotalIn && daily.Types.Sum(x => x.Out) == daily.TotalOut, "daily summary includes every account type");
        var index = await treasury.Index();
        check(index.ByType.Count == 4 && index.Total == await db.Set<CashAccount>().SumAsync(x => x.CurrentBalance) && index.WalletTotal == index.TotalOf(CashAccountType.VodafoneCash), "balances by type cover Cash / Vodafone Cash / InstaPay / Bank");
        check(index.Accounts.Single(x => x.Id == voda).LimitWarning != null && index.Accounts.Single(x => x.Id == cash).LimitWarning == null, "the daily limit raises an informational warning only");

        // Account statement includes the new types and fee rows.
        var statement = await treasury.Statement(voda, date.AddDays(-30), BusinessClock.Today);
        check(statement != null && statement.Rows.Any(x => x.Kind == CashTransactionKind.Fee) && statement.ClosingBalance == (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == voda)).CurrentBalance, "account statement of a wallet includes fees and closes at the balance");

        // Change of account type: only without movements.
        var movable = await treasury.Save(Form("Movable account", CashAccountType.InstaPay));
        var movableVersion = Convert.ToBase64String((await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == movable)).Version);
        await treasury.Save(new CashAccountFormViewModel { Id = movable, Name = "Movable account", Type = CashAccountType.Bank, AllowNegative = true, BankName = "X", Version = movableVersion });
        db.ChangeTracker.Clear();
        var moved = await db.Set<CashAccount>().Include(x => x.LinkedAccount).AsNoTracking().SingleAsync(x => x.Id == movable);
        var settings = await journal.Settings();
        check(moved.Type == CashAccountType.Bank && moved.LinkedAccount!.ParentId == settings.BankParentAccountId && moved.LinkedAccount.Code.StartsWith("1102"), "an account without movements can change type and its GL account moves to the new parent");
        await treasury.ChangeType(movable, CashAccountType.VodafoneCash);
        check((await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == movable)).Type == CashAccountType.VodafoneCash, "the change-type action works for an account with no movements");
        await reject(() => treasury.ChangeType(strict, CashAccountType.Bank), "an account with movements cannot change type");
        var instaVersion = Convert.ToBase64String((await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == insta)).Version);
        await reject(() => treasury.Save(new CashAccountFormViewModel { Id = insta, Name = "InstaPay shop", Type = CashAccountType.Bank, AllowNegative = true, Version = instaVersion }), "editing the type of an account with movements is refused");

        // Coverage audit: complete after a mixed sequence with cancellations, and failing when a payment lacks its movement.
        var random = new Random(59);
        var cancellable = new List<int>();
        var methods = new[] { PaymentMethod.Cash, PaymentMethod.BankTransfer, PaymentMethod.VodafoneCash, PaymentMethod.InstaPay };
        for (var i = 0; i < 80; i++)
        {
            try
            {
                switch (random.Next(7))
                {
                    case 0: cancellable.Add(await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = random.Next(1, 300), Method = methods[random.Next(4)] })); break;
                    case 1: cancellable.Add(await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = random.Next(1, 300), Method = methods[random.Next(4)] })); break;
                    case 2:
                        var wallet = random.Next(2) == 0;
                        cancellable.Add(await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = random.Next(10, 300), Method = wallet ? PaymentMethod.VodafoneCash : PaymentMethod.InstaPay, CashAccountId = wallet ? voda : insta, ApplyFee = true }));
                        break;
                    case 3: await treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = new[] { cash, bank, voda, insta }[random.Next(4)], ToAccountId = new[] { bank, voda, insta, feeBank }[random.Next(4)], Amount = random.Next(1, 100) }); break;
                    case 4: if (cancellable.Count > 0) { var pick = cancellable[random.Next(cancellable.Count)]; cancellable.Remove(pick); await ledger.CancelPayment(pick, "random"); } break;
                    case 5:
                        var t = await db.Set<CashTransfer>().Where(x => !x.Cancelled).OrderBy(x => x.Id).Skip(random.Next(4)).Select(x => (int?)x.Id).FirstOrDefaultAsync();
                        if (t != null) await treasury.CancelTransfer(t.Value, "random");
                        break;
                    default: await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = date, CategoryId = category.Id, Name = "random " + i, Amount = random.Next(1, 50), Method = methods[random.Next(4)] }); break;
                }
            }
            catch (BusinessException) { db.ChangeTracker.Clear(); }
        }
        await Balanced(db, check, "after the mixed random sequence");
        var coverage = await reports.Coverage();
        check(coverage.Ok, "coverage audit: every non-cancelled money event has exactly one matching movement (" + string.Join("; ", coverage.Violations.Take(3)) + ")");
        var ghost = new PartyPayment { RequestKey = Guid.NewGuid(), PartyId = customer.Id, Date = date, Amount = 77, Method = PaymentMethod.Cash, CashAccountId = cash };
        db.Add(ghost);
        await db.SaveChangesAsync();
        var broken = await reports.Coverage();
        check(!broken.Ok && broken.Violations.Any(x => x.Contains("#" + ghost.Id)), "coverage audit FAILS when a payment has no treasury movement");
        db.Remove(ghost);
        await db.SaveChangesAsync();
        db.Add(new CashTransaction { CashAccountId = cash, Date = date, Amount = 5, Kind = CashTransactionKind.CustomerReceipt, Description = "orphan" });
        await db.SaveChangesAsync();
        check(!(await reports.Coverage()).Ok, "coverage audit FAILS for a movement that has no source or breaks the balance cache");
    }

    // ------------------------------------------------------------------ 2. GL: linked accounts, fees and reconciliation (accounting active)
    private static async Task Ledgered(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check)
    {
        var accounting = sp.GetRequiredService<AccountingService>();
        var journal = sp.GetRequiredService<JournalPostingService>();
        var treasury = sp.GetRequiredService<TreasuryService>();
        var ledger = sp.GetRequiredService<LedgerService>();
        var expenses = sp.GetRequiredService<ExpenseService>();
        var cheques = sp.GetRequiredService<ChequeService>();
        var reports = sp.GetRequiredService<TreasuryReportService>();
        var s = await journal.Settings();
        var chart = await db.Set<Account>().AsNoTracking().ToDictionaryAsync(x => x.Id);
        check(chart[s.MobileWalletsParentAccountId].Code == "1108" && !chart[s.MobileWalletsParentAccountId].IsPosting && chart[s.InstaPayParentAccountId].Code == "1109" && !chart[s.InstaPayParentAccountId].IsPosting
            && chart[s.BankFeesAccountId].Code == "6207" && chart[s.BankFeesAccountId].Type == AccountType.Expense, "settings map the mobile-wallet and InstaPay parents and the bank-fees expense account");
        var voda = await treasury.Save(new CashAccountFormViewModel { Name = "GL wallet", Type = CashAccountType.VodafoneCash, AccountReference = "010****1111", AllowNegative = true, FeePercent = 1 });
        var insta = await treasury.Save(new CashAccountFormViewModel { Name = "GL insta", Type = CashAccountType.InstaPay, AccountReference = "gl@bank", AllowNegative = true, FixedFee = 3 });
        db.ChangeTracker.Clear();
        var created = await db.Set<CashAccount>().Include(x => x.LinkedAccount).AsNoTracking().Where(x => x.Id == voda || x.Id == insta).ToListAsync();
        check(created.Single(x => x.Id == voda).LinkedAccount!.ParentId == s.MobileWalletsParentAccountId && created.Single(x => x.Id == insta).LinkedAccount!.ParentId == s.InstaPayParentAccountId
            && created.All(x => x.LinkedAccount!.Code.Length == 7 && x.LinkedAccount.IsPosting), "creating an account auto-creates its GL account under the wallet / InstaPay parent");
        var bank = (await db.Set<CashAccount>().SingleAsync(x => x.IsDefaultForBank)).Id;
        var customer = new Party { Name = "GL types customer", Kind = PartyKind.Customer };
        var supplier = new Party { Name = "GL types supplier", Kind = PartyKind.Supplier };
        var category = new ExpenseCategory { Name = "GL types category" };
        db.AddRange(customer, supplier, category);
        await db.SaveChangesAsync();
        var activation = BusinessClock.Today.AddDays(-30);
        await accounting.Activate(new ActivationViewModel { Date = activation, Confirm = true });
        var date = BusinessClock.Today.AddDays(-5);
        var entriesBefore = await db.Set<JournalEntry>().CountAsync();
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = voda, Date = activation, Amount = 500 });
        await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = insta, Date = activation, Amount = 300 });
        var pay = await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 1000, Method = PaymentMethod.VodafoneCash, ApplyFee = true });
        await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 100, Method = PaymentMethod.InstaPay, ApplyFee = true });
        var expense = await expenses.Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = date, CategoryId = category.Id, Name = "GL wallet expense", Amount = 50, Method = PaymentMethod.VodafoneCash, ApplyFee = true });
        await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 200, Method = PaymentMethod.Cash });
        await treasury.Transfer(new CreateTransferViewModel { Date = date, FromAccountId = voda, ToAccountId = bank, Amount = 400 });
        await cheques.Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 90, Date = date, DueDate = date, Reference = "GL59-1", Bank = "B" });
        var chequeId = (await db.Set<Cheque>().AsNoTracking().SingleAsync(x => x.Number == "GL59-1")).Id;
        await Reconciled(db, sp, check, "a pending cheque changes no GL balance");
        await cheques.ChangeStatus(chequeId, ChequeStatus.Cashed, bank);
        await Reconciled(db, sp, check, "after money events in every type");
        db.ChangeTracker.Clear();
        var feeEntry = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).Where(x => x.SourceType == JournalSourceType.TreasuryFee).OrderBy(x => x.Id).FirstAsync();
        check(feeEntry.Lines.Count == 2 && feeEntry.Lines.Single(x => x.AccountId == s.BankFeesAccountId).Debit == 10 && feeEntry.Lines.Single(x => x.AccountId == created.Single(c => c.Id == voda).LinkedAccountId).Credit == 10, "a fee posts Dr bank-fees expense / Cr the account's GL account");
        check(await db.Set<JournalEntry>().CountAsync(x => x.SourceType == JournalSourceType.TreasuryFee) == 3, "each fee has exactly one journal entry");
        await ledger.CancelPayment(pay, "oops");
        await Reconciled(db, sp, check, "after cancelling a payment with a fee");
        check(await db.Set<JournalEntry>().CountAsync(x => x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == JournalSourceType.TreasuryFee) == 1, "cancelling the parent reverses the fee's journal entry");
        var expenseRow = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == expense);
        await sp.GetRequiredService<FinancialCorrectionService>().Reverse(new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = expense, Version = Convert.ToBase64String(expenseRow.Version), Date = BusinessClock.Today, Reason = "wrong" });
        await Reconciled(db, sp, check, "after reversing an expense with a fee");
        foreach (var a in await db.Set<CashAccount>().AsNoTracking().ToListAsync())
        {
            var gl = await db.Set<JournalLine>().Where(x => x.AccountId == a.LinkedAccountId).SumAsync(x => x.Debit - x.Credit);
            check(gl == a.CurrentBalance, $"GL balance equals account balance for {a.Name} ({a.Type})");
        }
        var coverage = await reports.Coverage();
        check(coverage.Ok, "coverage stays complete with accounting active (" + string.Join("; ", coverage.Violations.Take(3)) + ")");
        check(await db.Set<JournalEntry>().CountAsync() > entriesBefore, "events after activation are journaled");
        // Linking step: an account whose GL link was lost gets a new one, without posting anything.
        var orphan = await treasury.Save(Form("Unlinked wallet", CashAccountType.VodafoneCash));
        await db.Database.ExecuteSqlRawAsync("UPDATE CashAccount SET LinkedAccountId = NULL WHERE Id = {0}", orphan);
        db.ChangeTracker.Clear();
        var journalCount = await db.Set<JournalEntry>().CountAsync();
        var linked = await journal.LinkMissingCashGl();
        check(linked == 1 && (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == orphan)).LinkedAccountId != null && await db.Set<JournalEntry>().CountAsync() == journalCount, "the linking step creates missing GL accounts without posting any entry");
    }

    private static async Task Reconciled(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, string stage)
    {
        db.ChangeTracker.Clear();
        var integrity = await sp.GetRequiredService<AccountingService>().Integrity();
        foreach (var c in integrity.Checks)
            check(c.Difference == 0, $"GL reconciliation ({stage}): {c.Name}");
        check(integrity.UnbalancedEntries.Count == 0, $"every journal entry is balanced ({stage})");
    }

    // ------------------------------------------------------------------ 3. access control
    private static void Authorization(IServiceProvider provider, Action<bool, string> check)
    {
        foreach (var controller in new[] { typeof(TreasuryController), typeof(ChequesController), typeof(ReconciliationsController) })
        {
            var policy = controller.GetCustomAttributes<AuthorizeAttribute>().Select(x => x.Policy).ToList();
            var anonymous = controller.GetMethods().Any(m => m.GetCustomAttribute<AllowAnonymousAttribute>() != null) || controller.GetCustomAttribute<AllowAnonymousAttribute>() != null;
            check(policy.Contains("Finance") && !anonymous, controller.Name + " requires the Finance policy on every action, including Movements and the cheque portfolio");
        }
        var export = typeof(ExportController).GetMethod(nameof(ExportController.TreasuryMovements))!;
        check(export.GetCustomAttributes<AuthorizeAttribute>().Any(x => x.Policy == "Finance"), "the movements Excel export requires the Finance policy");
        check(typeof(TreasuryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Any(m => m.Name is nameof(TreasuryController.Movements) or nameof(TreasuryController.Cheques) or nameof(TreasuryController.ChangeType)),
            "the movements, cheque portfolio and change-type actions live on the Finance-only treasury controller");
        var finance = provider.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync("Finance").GetAwaiter().GetResult();
        var roles = finance!.Requirements.OfType<RolesAuthorizationRequirement>().SelectMany(x => x.AllowedRoles).ToList();
        check(roles.Contains("Admin") && roles.Contains("Owner") && !roles.Contains("Employee"), "an Employee cannot reach any treasury screen by URL (the Finance policy excludes the Employee role)");
    }

    // ------------------------------------------------------------------ 4. upgrade of a populated database
    private static async Task Upgrade(IServiceProvider provider, string connection, Action<bool, string> check)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(new SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_TypesUpgrade_" + Guid.NewGuid().ToString("N") }.ConnectionString);
        var migrator = db.GetService<IMigrator>();
        const string previous = "20261209224242_CompanySettingsAndPrintLog";
        try
        {
            await migrator.MigrateAsync(previous);
            var date = new DateOnly(2026, 3, 1);
            var customer = await TreasuryTests.Insert(db, "Parties", new() { ["Name"] = "Upgrade customer", ["Kind"] = 1, ["IsActive"] = true });
            var extraBank = await TreasuryTests.Insert(db, "CashAccount", new() { ["Name"] = "Legacy extra bank", ["Type"] = 2, ["BankName"] = "Old", ["AccountReference"] = "", ["IsActive"] = true, ["AllowNegative"] = true, ["IsDefaultForCash"] = false, ["IsDefaultForBank"] = false, ["CurrentBalance"] = 0m });
            var defaultCash = (await db.Database.SqlQueryRaw<int>("SELECT Id AS [Value] FROM CashAccount WHERE IsDefaultForCash = 1").ToListAsync()).Single();
            await TreasuryTests.Insert(db, "Payment", new() { ["RequestKey"] = Guid.NewGuid(), ["PartyId"] = customer, ["Date"] = date, ["Amount"] = 500m, ["Method"] = 0, ["CashAccountId"] = defaultCash });
            var before = await db.Database.SqlQueryRaw<string>("SELECT CONCAT(Id,'|',Type,'|',CONVERT(varchar(30),CurrentBalance),'|',IsDefaultForCash,'|',IsDefaultForBank,'|',IsActive) AS [Value] FROM CashAccount ORDER BY Id").ToListAsync();
            var entries = (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM JournalEntry").ToListAsync()).Single();
            await migrator.MigrateAsync();
            var accounts = await db.Set<CashAccount>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();
            string Format(CashAccount x) => string.Join("|", x.Id, (int)x.Type, x.CurrentBalance.ToString("0.00", CultureInfo.InvariantCulture), x.IsDefaultForCash ? 1 : 0, x.IsDefaultForBank ? 1 : 0, x.IsActive ? 1 : 0);
            check(accounts.Select(Format).SequenceEqual(before), "upgrade keeps every existing account with its type, balance, defaults and status");
            check(accounts.All(x => x.Type is CashAccountType.Cash or CashAccountType.Bank) && accounts.All(x => x.ProviderName == "" && x.FeePercent == null && x.FixedFee == null && x.DailyLimit == null && !x.IsDefaultForVodafoneCash && !x.IsDefaultForInstaPay),
                "existing accounts keep their types and get no fee, limit or new-type default");
            var settings = await db.Set<AccountingSettings>().AsNoTracking().SingleAsync();
            var chart = await db.Set<Account>().AsNoTracking().ToDictionaryAsync(x => x.Id);
            check(chart[settings.MobileWalletsParentAccountId].Code == "1108" && chart[settings.InstaPayParentAccountId].Code == "1109" && chart[settings.BankFeesAccountId].Code == "6207", "upgrade creates and maps the new GL parents");
            var legacy = accounts.Single(x => x.Id == extraBank);
            check(legacy.LinkedAccountId != null && chart[legacy.LinkedAccountId.Value].ParentId == settings.BankParentAccountId, "upgrade links a GL account for an existing account that had none");
            check(await db.Set<JournalEntry>().CountAsync() == entries, "upgrade posts no journal entry");
            check(await db.Set<PartyPayment>().CountAsync() == 1 && (await db.Set<PartyPayment>().SingleAsync()).Method == PaymentMethod.Cash, "existing Cash payments stay valid");
            // Downgrade with nothing new is allowed and reversible.
            await migrator.MigrateAsync(previous);
            await migrator.MigrateAsync();
            check(await db.Set<CashAccount>().CountAsync() == accounts.Count, "downgrade without new-type data is allowed and re-upgrades cleanly");
            var treasury = scope.ServiceProvider.GetRequiredService<TreasuryService>();
            var wallet = await treasury.Save(new CashAccountFormViewModel { Name = "Upgrade wallet", Type = CashAccountType.VodafoneCash, AccountReference = "010****0000", FixedFee = 1 });
            try { await migrator.MigrateAsync(previous); throw new Exception("Expected refusal"); }
            catch (SqlException ex) when (ex.Number == 51062) { check(true, "downgrade refuses while a Vodafone Cash / InstaPay account exists"); }
            await treasury.AddOpening(new OpeningBalanceViewModel { CashAccountId = wallet, Date = date, Amount = 100 });
            await scope.ServiceProvider.GetRequiredService<LedgerService>().Pay(new RecordPaymentViewModel { PartyId = customer, Date = date.AddDays(1), Amount = 50, Method = PaymentMethod.Other, CashAccountId = wallet, ApplyFee = true });
            check(await db.Set<CashTransaction>().AnyAsync(x => x.Kind == CashTransactionKind.Fee), "a fee movement exists after the upgrade");
            try { await migrator.MigrateAsync(previous); throw new Exception("Expected refusal"); }
            catch (SqlException ex) when (ex.Number == 51062) { check(true, "downgrade refuses while fee transactions exist"); }
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
