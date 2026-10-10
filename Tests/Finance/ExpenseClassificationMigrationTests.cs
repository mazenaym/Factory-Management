using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Finance;

public static class ExpenseClassificationMigrationTests
{
    public static async Task Run(IServiceProvider provider, string connection, Action<bool, string> check)
    {
        using var scope = provider.CreateScope(); var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(new SqlConnectionStringBuilder(connection) { InitialCatalog = "PlasticFactory_ExpenseUpgrade_" + Guid.NewGuid().ToString("N") }.ConnectionString);
        var migrator = db.GetService<IMigrator>(); const string previous = "20261008133911_SaleAllocationUnitCost";
        try
        {
            await migrator.MigrateAsync(previous);
            var category = new ExpenseCategory { Name = "Legacy electricity" }; db.Add(category); await db.SaveChangesAsync();
            var date = BusinessClock.Today;
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Expense (ExpenseCategoryId,Amount,Date,Description,Method,Reference,Notes,DocumentId,CreatedAt,CreatedBy,UpdatedAt,UpdatedBy) VALUES ({category.Id},{55m},{date},N'Old paper expense',0,N'OLD-EXP',N'Keep original notes',NULL,{new DateTime(2026, 1, 1)},N'legacy',{new DateTime(2026, 1, 2)},N'legacy')");
            var key = Guid.NewGuid(); var form = new CreateExpenseViewModel { RequestKey = key, Date = date, CategoryId = category.Id, Amount = 55, Name = "Old paper expense", Notes = "Keep original notes", Reference = "OLD-EXP" };
            // A genuine pre-classification request fingerprint and result, not the new payload shape.
            db.Add(new FinancialRequest { RequestKey = key, Operation = "Expense", Result = 0, PayloadHash = RequestFingerprint.Hash(new
            { form.Date, Amount = form.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), form.CategoryId, form.DocumentId, form.Name, form.Notes, form.Method, form.Reference }) });
            await db.SaveChangesAsync();
            async Task<string> Evidence() => (await db.Database.SqlQueryRaw<string>("SELECT (SELECT Id,ExpenseCategoryId,Amount,Date,Description,Method,Reference,Notes,DocumentId,CreatedAt,CreatedBy,UpdatedAt,UpdatedBy,CONVERT(varchar(16),Version,2) AS Version FROM Expense ORDER BY Id FOR JSON PATH) AS [Value]").ToListAsync()).Single();
            var original = await Evidence(); await migrator.MigrateAsync();
            var expense = await db.Set<Expense>().AsNoTracking().SingleAsync();
            check(expense.AccountingTreatment == null && expense.AllocationStatus == null && expense.InventoryBatchId == null && original == await Evidence(),
                "expense migration preserves all legacy evidence including rowversion and leaves accounting treatment unknown");
            check(await services.GetRequiredService<ExpenseService>().Create(form) == 0 && await db.Set<Expense>().CountAsync() == 1,
                "old successful expense request replays its historical result without duplicating or reclassifying expense");
            await migrator.MigrateAsync(previous);
            check(original == await Evidence(), "expense schema downgrade before classification preserves original historical records");
            await migrator.MigrateAsync();
            await services.GetRequiredService<ExpenseClassificationService>().Review(new ReviewExpenseViewModel { Id = expense.Id, Version = Convert.ToBase64String(expense.Version),
                AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Reason = "Owner reviewed historical receipt" });
            check(original == await Evidence() && await db.Set<ExpenseClassificationReview>().CountAsync() == 1, "historical classification requires explicit audited review and never rewrites old expense");
            try { await migrator.MigrateAsync(previous); throw new Exception("Expected classified-history downgrade refusal"); }
            catch (SqlException ex) when (ex.Number == 51045)
            { check(await db.Set<ExpenseClassificationReview>().CountAsync() == 1 && original == await Evidence(), "migration refuses destructive downgrade after classification audit evidence exists"); }
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
