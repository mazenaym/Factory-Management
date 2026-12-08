using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Finance;

public static class PurchaseExpenseTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection)
        { InitialCatalog = "PlasticFactory_PurchaseExpenses_" + Guid.NewGuid().ToString("N") }.ConnectionString);
        try
        {
            await db.Database.MigrateAsync();
            var supplier = new Party { Name = "Purchase expenses supplier", Kind = PartyKind.Supplier };
            var item = new Item { Code = "PUR-EXP", Name = "Purchase expenses material" };
            var transport = new ExpenseCategory { Name = "نقل" };
            var labour = new ExpenseCategory { Name = "عمالة" };
            db.AddRange(supplier, item, transport, labour); await db.SaveChangesAsync();
            var date = BusinessClock.Today;
            var purchases = sp.GetRequiredService<PurchaseService>();
            var expenses = sp.GetRequiredService<ExpenseService>();
            var corrections = sp.GetRequiredService<FinancialCorrectionService>();
            var form = new CreatePurchaseViewModel
            {
                Date = date, SupplierId = supplier.Id, Paid = 100,
                Lines = [new() { ItemId = item.Id, Quantity = 100, UnitPrice = 10 }],
                Expenses = [new() { CategoryId = transport.Id, Description = "نقل الوارد", Amount = 50 },
                    new() { CategoryId = labour.Id, Description = "تنزيل الوارد", Amount = 20, Method = PaymentMethod.BankTransfer }]
            };
            var id = await purchases.Create(form);
            var document = await db.Documents.AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == id);
            var saved = await db.Set<Expense>().AsNoTracking().Where(x => x.PurchaseDocumentId == id).OrderBy(x => x.Id).ToListAsync();
            check(document.Total == 1000 && document.Lines.Single().UnitPrice == 10, "purchase expenses leave invoice total and KG price unchanged");
            check(await db.Batches.SumAsync(x => x.RemainingCost) == 1000 && await db.Batches.SumAsync(x => x.AvailableKg) == 100, "purchase expenses never capitalize into inventory");
            check(await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount) == 900, "purchase expenses leave supplier debt and invoice payment unchanged");
            check(saved.Count == 2 && saved.Sum(x => x.Amount) == 70 && saved.All(x => x.Date == date && x.DocumentId == null && x.InventoryBatchId == null
                && x.AccountingTreatment == ExpenseAccountingTreatment.PeriodOperating && x.AllocationStatus == ExpenseAllocationStatus.NotApplicable), "receipt expenses persist as separate classified accounting entries");
            check(saved[1].Method == PaymentMethod.BankTransfer, "purchase expense payment method is retained independently");
            check(await purchases.Create(form) == id && await db.Set<Expense>().CountAsync() == 2, "purchase replay does not duplicate expenses");
            form.Expenses[0].Amount = 51;
            await reject(() => purchases.Create(form), "changed purchase expense cannot reuse an existing request key");
            form.Expenses[0].Amount = 50;
            var accounts = await sp.GetRequiredService<WorkbenchReadService>().Accounts("suppliers", null, 1);
            check(accounts.MonthExpenses == 70 && accounts.ExpenseCategories.Single(x => x.CategoryId == transport.Id).Amount == 50
                && accounts.ExpenseCategories.Single(x => x.CategoryId == labour.Id).Amount == 20, "accounts show transport and labour totals independently");
            var report = await sp.GetRequiredService<ReportService>().Get("Expense", date, date, 1, categoryId: transport.Id);
            check(report.Rows.Count == 1 && report.ExpenseCategories.Single().Amount == 50 && report.Rows[0][^1] == id.ToString(), "expense ledger filters by category and retains receipt context");
            var profit = await sp.GetRequiredService<ProfitabilityReportService>().Get(new ProfitabilityFilter { Section = "Expenses", From = date, To = date });
            check(profit.Totals.Single(x => x.Label == "مصروفات فترة مصنفة (المعروف فقط)").Value == 70, "receipt expenses flow into existing accounting profitability reports");
            var docsBefore = await db.Documents.CountAsync();
            var expensesBefore = await db.Set<Expense>().CountAsync();
            var stockBefore = await db.Batches.SumAsync(x => x.RemainingCost);
            CreatePurchaseViewModel Invalid() => new() { Date = date, SupplierId = supplier.Id, Lines = form.Lines,
                Expenses = [new() { CategoryId = transport.Id, Description = "Valid", Amount = 1 }, new() { CategoryId = int.MaxValue, Description = "Invalid", Amount = 1 }] };
            var bad = Invalid();
            await reject(() => purchases.Create(bad), "invalid expense category rejects entire purchase");
            bad = Invalid(); bad.Expenses.RemoveAt(1); bad.Expenses[0].Amount = 1.001m;
            await reject(() => purchases.Create(bad), "purchase expense rejects excessive monetary precision");
            bad = Invalid(); bad.Expenses.RemoveAt(1); bad.Expenses[0].Amount = -1;
            await reject(() => purchases.Create(bad), "purchase expense rejects negative amounts");
            bad = Invalid(); bad.Expenses.RemoveAt(1); bad.Expenses[0].Method = PaymentMethod.Cheque;
            await reject(() => purchases.Create(bad), "purchase expense rejects an uncashed cheque");
            bad = Invalid(); bad.Expenses.RemoveAt(1); bad.Expenses[0].Description = " ";
            await reject(() => purchases.Create(bad), "purchase expense requires a description");
            check(await db.Documents.CountAsync() == docsBefore && await db.Set<Expense>().CountAsync() == expensesBefore
                && await db.Batches.SumAsync(x => x.RemainingCost) == stockBefore, "failed purchase expense validation leaves no partial purchase or accounting entries");
            var reversal = new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = saved[0].Id, Date = date, Reason = "Correct transport amount" };
            await corrections.Preview(reversal); await corrections.Reverse(reversal);
            check((await ExpenseSummaryQuery.Categories(db, date, date)).Single(x => x.CategoryId == transport.Id).Amount == 0, "expense reversal nets category totals without deleting source receipt link");
            var replacement = new CreateExpenseViewModel { Date = date, CategoryId = transport.Id, Name = "نقل مصحح", Amount = 45,
                PurchaseDocumentId = id, AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating };
            await expenses.Create(replacement);
            check((await ExpenseSummaryQuery.Categories(db, date, date)).Single(x => x.CategoryId == transport.Id).Amount == 45, "corrected expense retains receipt context and replaces category amount");
            await sp.GetRequiredService<CancellationService>().Cancel(id, "Return receipt");
            check(await db.Set<Expense>().Where(x => x.PurchaseDocumentId == id && x.Correction == null).SumAsync(x => x.Amount) == 65,
                "purchase cancellation preserves separately paid expenses in accounts");
            replacement.RequestKey = Guid.NewGuid();
            await reject(() => expenses.Create(replacement), "cannot add new expenses to cancelled receipt");
            // Prior-month originals reversed this month must contribute their signed correction this month.
            var old = new CreateExpenseViewModel { Date = date.AddMonths(-1), CategoryId = labour.Id, Name = "Prior month", Amount = 12,
                AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating };
            var oldId = await expenses.Create(old);
            reversal = new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = oldId, Date = date, Reason = "Reverse prior month" };
            await corrections.Preview(reversal); await corrections.Reverse(reversal);
            accounts = await sp.GetRequiredService<WorkbenchReadService>().Accounts("suppliers", null, 1);
            check(accounts.MonthExpenses == 53 && accounts.ExpenseCategories.Single(x => x.CategoryId == labour.Id).Amount == 8,
                "monthly category totals use correction dates across month boundaries");
            report = await sp.GetRequiredService<ReportService>().Get("Expense", date, date, 2);
            check(report.Rows.Count == 0 && report.ExpenseCategories.Sum(x => x.Amount) == 53, "category summary spans all matching records independently of pagination");
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
