using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Finance;

public static class FinancialIdempotencyTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 8);
        var expense = new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, CategoryId = await db.Set<ExpenseCategory>().Select(x => x.Id).FirstAsync(), Name = "Replay expense", Amount = 17, Date = date, Notes = "idempotency" };
        var advance = new CreateAdvanceViewModel { WorkerId = await db.Set<Worker>().Where(x => x.IsActive).Select(x => x.Id).FirstAsync(), Amount = 19, Date = date, Notes = "idempotency" };
        var installment = await db.Set<AssociationInstallment>().Where(x => x.Amount > x.Payments.Sum(p => p.Amount)).Select(x => x.Id).FirstAsync();
        var paymentKey = Guid.NewGuid();

        // Independent contexts exercise the real SQL transaction lock and durable replay.
        async Task<int> RunRequest(int operation)
        {
            using var scope = services.CreateScope();
            var scoped = scope.ServiceProvider;
            scoped.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            return operation switch
            {
                0 => await scoped.GetRequiredService<ExpenseService>().Create(expense),
                1 => await scoped.GetRequiredService<WorkerAdvanceService>().Create(advance),
                _ => await scoped.GetRequiredService<AssociationService>().PayInstallment(installment, 1, date, paymentKey)
            };
        }
        var beforeExpenses = await db.Set<Expense>().CountAsync();
        var beforeAdvances = await db.Set<WorkerAdvance>().CountAsync();
        var beforePayments = await db.Set<AssociationPayment>().CountAsync();
        for (int operation = 0; operation < 3; operation++)
        {
            var results = await Task.WhenAll(RunRequest(operation), RunRequest(operation));
            check(results[0] == results[1] && results[0] == await RunRequest(operation), "financial replay returns original result " + operation);
        }
        check(await db.Set<Expense>().CountAsync() == beforeExpenses + 1, "concurrent expense requests have one effect");
        check(await db.Set<WorkerAdvance>().CountAsync() == beforeAdvances + 1, "concurrent advance requests have one effect");
        check(await db.Set<AssociationPayment>().CountAsync() == beforePayments + 1, "concurrent association requests have one effect");
        expense.Notes = "changed";
        await reject(() => RunRequest(0), "expense rejects changed payload");
        advance.Amount++;
        await reject(() => RunRequest(1), "advance rejects changed payload");
        var associations = services.GetRequiredService<AssociationService>();
        await reject(() => associations.PayInstallment(installment, 2, date, paymentKey), "association rejects changed payload");
        await reject(() => associations.PayInstallment(installment, 1, date, Guid.Empty), "missing key rejected");
        await reject(() => associations.PayInstallment(installment, 1, date, expense.RequestKey), "key cannot be reused across operations");
        var expenses = services.GetRequiredService<ExpenseService>();
        expense.RequestKey = Guid.NewGuid();
        expense.Amount = -1;
        await reject(() => expenses.Create(expense), "failed request rolls back");
        check(!await db.Set<FinancialRequest>().AnyAsync(x => x.RequestKey == expense.RequestKey), "failed request does not consume key");
        expense.Amount = 17;
        await expenses.Create(expense);
        check(await db.Set<Expense>().CountAsync() == beforeExpenses + 2, "corrected failed request and new key succeed");
    }
}
