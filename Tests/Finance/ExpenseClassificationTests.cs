using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Finance;

public static class ExpenseClassificationTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        using var scope = provider.CreateScope(); var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection)
        { InitialCatalog = "PlasticFactory_ExpenseClassification_Test_" + Guid.NewGuid().ToString("N") }.ConnectionString);
        try { await db.Database.MigrateAsync(); await Run(db, services, check, reject); }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
    private static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = BusinessClock.Today; var raw = new Item { Code = "EXP-RAW", Name = "Expense raw", Stage = MaterialStage.Mixed };
        var finished = new Item { Code = "EXP-FIN", Name = "Expense finished", Stage = MaterialStage.Granulated };
        var customer = new Party { Name = "Expense customer", Kind = PartyKind.Customer };
        var category = new ExpenseCategory { Name = "Electricity" }; var stage = new ProductionStage { Name = "Expense test stage" };
        db.AddRange(raw, finished, customer, category, stage); await db.SaveChangesAsync();
        var opening = await services.GetRequiredService<OpeningInventoryService>().Create(new CreateOpeningInventoryViewModel { Date = date, ItemId = raw.Id, Stage = raw.Stage, Quantity = 200, HistoricalCost = 2000 });
        var input = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == opening);
        var operation = await services.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel { Date = date, ProductionStageId = stage.Id, OtherDirectCost = 300,
            Inputs = [new() { BatchId = input.Id, Quantity = 100 }], Lines = [new() { ItemId = finished.Id, Quantity = 100 }] });
        var output = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == operation);
        var unrelated = await services.GetRequiredService<OpeningInventoryService>().Create(new CreateOpeningInventoryViewModel { Date = date, ItemId = raw.Id, Stage = raw.Stage, Quantity = 1, HistoricalCost = 1 });
        var unrelatedBatch = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == unrelated);
        var expenses = services.GetRequiredService<ExpenseService>(); var classification = services.GetRequiredService<ExpenseClassificationService>();
        var reports = services.GetRequiredService<ProfitabilityReportService>(); var corrections = services.GetRequiredService<FinancialCorrectionService>();
        CreateExpenseViewModel Form(ExpenseAccountingTreatment treatment, decimal amount = 100) => new() { AccountingTreatment = treatment, Amount = amount, CategoryId = category.Id, Name = "Actual paid expense", Date = date };
        CreateExpenseViewModel Direct(decimal amount, string reference) { var f = Form(ExpenseAccountingTreatment.DirectProduction, amount); f.DocumentId = operation; f.InventoryBatchId = output.Id; f.Reference = reference; f.ConfirmIncludedInOperationCost = true; return f; }
        async Task<string> Stock() => JsonSerializer.Serialize(new { Batches = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.OriginalCost, x.RemainingCost, x.AvailableKg, x.Version }).ToListAsync(),
            Movements = await db.Set<InventoryTransaction>().CountAsync(), Inputs = await db.Set<TransformationInput>().CountAsync(), Allocations = await db.Set<SalesBatchAllocation>().CountAsync(), Ledger = await db.Set<LedgerEntry>().CountAsync() });
        var before = await Stock(); var direct = Direct(100, "invoice/fee-1"); var id = await expenses.Create(direct);
        var record = await db.Set<Expense>().AsNoTracking().Include(x => x.DirectCostLink).SingleAsync(x => x.Id == id);
        check(record.AccountingTreatment == ExpenseAccountingTreatment.DirectProduction && record.AllocationStatus == ExpenseAllocationStatus.IncludedInOperationCost && record.InventoryBatchId == output.Id
            && record.DirectCostLink!.CostKey == "INVOICE/FEE-1", "direct paid expense links eligible operation and batch with unique normalized cost evidence");
        check(await Stock() == before && await db.Documents.Where(x => x.Id == operation).Select(x => x.DirectCost).SingleAsync() == 300,
            "direct expense documents existing cost once without recreating inventory or production costs");
        check(await expenses.Create(direct) == id && await db.Set<Expense>().CountAsync() == 1, "expense request replay cannot duplicate paid expense or capitalized cost");
        direct.Amount = 101; await reject(() => expenses.Create(direct), "expense replay rejects changed cost classification payload"); direct.Amount = 100;
        await reject(() => expenses.Create(Direct(100, " Invoice/Fee-1 ")), "duplicate economic cost reference rejected even with another request key");
        var duplicatePeriod = Form(ExpenseAccountingTreatment.PeriodOperating); duplicatePeriod.Reference = "invoice/fee-1";
        await reject(() => expenses.Create(duplicatePeriod), "same direct-cost receipt cannot be deducted again as period expense");
        var missing = Form(ExpenseAccountingTreatment.PeriodOperating); missing.AccountingTreatment = null;
        await reject(() => expenses.Create(missing), "new unknown accounting treatment rejected");
        var invalid = Form((ExpenseAccountingTreatment)999); await reject(() => expenses.Create(invalid), "invalid treatment rejected");
        var noOperation = Direct(1, "no-op"); noOperation.DocumentId = null;
        await reject(() => expenses.Create(noOperation), "direct expense requires operation");
        var wrongOperation = Direct(1, "wrong-op"); wrongOperation.DocumentId = opening;
        await reject(() => expenses.Create(wrongOperation), "opening or purchase is not eligible manufacturing operation");
        var wrongBatch = Direct(1, "wrong-batch"); wrongBatch.InventoryBatchId = unrelatedBatch.Id;
        await reject(() => expenses.Create(wrongBatch), "unrelated batch rejected by actual operation input/output relationship");
        var unconfirmed = Direct(1, "new-capitalization"); unconfirmed.ConfirmIncludedInOperationCost = false;
        await reject(() => expenses.Create(unconfirmed), "new cost cannot silently capitalize onto immutable posted operation");
        var over = Direct(201, "over-cap"); await reject(() => expenses.Create(over), "direct expense cannot exceed remaining documented direct cost capacity");
        var period = Form(ExpenseAccountingTreatment.PeriodOperating, 50); var periodId = await expenses.Create(period);
        var keyedPeriod = Form(ExpenseAccountingTreatment.PeriodOperating, 1); keyedPeriod.Reference = "period/not-capitalized";
        var keyedPeriodId = await expenses.Create(keyedPeriod);
        await reject(() => expenses.Create(Direct(1, keyedPeriod.Reference)), "previous period-cost receipt cannot be duplicated as new direct cost evidence");
        var keyedReversal = new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = keyedPeriodId, Date = date, Reason = "Remove test period fixture" };
        await services.GetRequiredService<FinancialCorrectionService>().Preview(keyedReversal); await services.GetRequiredService<FinancialCorrectionService>().Reverse(keyedReversal);
        var overhead = Form(ExpenseAccountingTreatment.SharedProductionOverhead, 80); var overheadId = await expenses.Create(overhead);
        check(await Stock() == before, "period and unallocated shared expenses never increase inventory or create party debt");
        check(await db.Set<Expense>().Where(x => x.Id == overheadId).Select(x => x.AllocationStatus).SingleAsync() == ExpenseAllocationStatus.Unallocated,
            "shared production overhead remains explicitly unallocated without policy");
        var badPeriod = Form(ExpenseAccountingTreatment.PeriodOperating); badPeriod.DocumentId = operation;
        await reject(() => expenses.Create(badPeriod), "period expense cannot masquerade as inventory cost link");
        var badShared = Form(ExpenseAccountingTreatment.SharedProductionOverhead); badShared.InventoryBatchId = output.Id;
        await reject(() => expenses.Create(badShared), "shared overhead cannot be assigned a batch without allocation policy");
        var sale = await services.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { Date = date, CustomerId = customer.Id, Lines = [new() { ItemId = finished.Id, Quantity = 50, UnitPrice = 20 }] });
        ProfitabilityFilter Filter(string section = "Monthly") => new() { Section = section, From = date, To = date };
        decimal? Total(ProfitabilityReportViewModel r, string label) => r.Totals.Single(x => x.Label == label).Value;
        var report = await reports.Get(Filter());
        check(Total(report, "إيراد البيع") == 1000 && Total(report, "تكلفة البضاعة المباعة") == 650 && Total(report, "مجمل الربح") == 350
            && Total(report, "مصروفات فترة مصنفة (المعروف فقط) — كل المصنع") == 50 && Total(report, "نتيجة التشغيل") == null,
            "historical COGS includes direct costs once and only classified period costs are deductible with overhead blocker visible");
        check(Total(report, "مصروف تصنيع عام غير موزع بالفترة — كل المصنع") == 80 && report.Notices.Any(x => x.Contains("غير موزع")), "unallocated overhead visibly prevents finalized operating profitability");
        async Task Reverse(int expenseId)
        {
            var f = new ReverseFinancialViewModel { Kind = FinancialCorrectionKind.Expense, Id = expenseId, Date = date, Reason = "Controlled correction" };
            await corrections.Preview(f); await corrections.Reverse(f);
        }
        await Reverse(overheadId);
        report = await reports.Get(Filter());
        check(Total(report, "نتيجة التشغيل") == 300 && Total(report, "مصروفات فترة معتمدة") == 50,
            "classified factory result deducts period expense exactly once and excludes reversed overhead from active totals");
        await Reverse(periodId);
        check(Total(await reports.Get(Filter()), "نتيجة التشغيل") == 350, "period expense reversal nets signed expense to zero without inventory effects");
        var afterSale = await Stock(); await Reverse(id);
        check(await Stock() == afterSale && await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == sale).SumAsync(x => x.Cost) == 650,
            "direct expense financial reversal preserves historical operation inventory and sale COGS");
        await reject(() => expenses.Create(Direct(100, "invoice/fee-1")), "reversed direct reference remains reserved for audit instead of being duplicated");

        var legacy = new Expense { Date = date, ExpenseCategoryId = category.Id, Amount = 20, Description = "Legacy review", DocumentId = opening, Notes = "Untouched original" };
        db.Add(legacy); await db.SaveChangesAsync();
        var original = JsonSerializer.Serialize(await db.Set<Expense>().AsNoTracking().Where(x => x.Id == legacy.Id)
            .Select(x => new { x.Id, x.Amount, x.Date, x.Description, x.DocumentId, x.AccountingTreatment, x.AllocationStatus, x.Notes, x.CreatedAt, x.UpdatedAt, x.CreatedBy, x.UpdatedBy, x.Version }).SingleAsync());
        report = await reports.Get(Filter());
        check(Total(report, "نتيجة التشغيل") == null && report.Notices.Any(x => x.Contains("غير مصنف")), "historical unknown treatment is readable but blocks finalized profitability with warning");
        var review = new ReviewExpenseViewModel { Id = legacy.Id, Version = Convert.ToBase64String(legacy.Version), AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Reason = "Reviewed original paper receipt" };
        await classification.Review(review);
        check(original == JsonSerializer.Serialize(await db.Set<Expense>().AsNoTracking().Where(x => x.Id == legacy.Id)
            .Select(x => new { x.Id, x.Amount, x.Date, x.Description, x.DocumentId, x.AccountingTreatment, x.AllocationStatus, x.Notes, x.CreatedAt, x.UpdatedAt, x.CreatedBy, x.UpdatedBy, x.Version }).SingleAsync()),
            "classification review preserves all original fields audit timestamps and rowversion");
        check(await classification.Review(review) == legacy.Id && await db.Set<ExpenseClassificationReview>().CountAsync() == 1, "classification review replay creates exactly one audited decision");
        check(Total(await reports.Get(Filter()), "نتيجة التشغيل") == 330, "explicit historical period classification participates once after reviewed evidence");
        review.RequestKey = Guid.NewGuid(); await reject(() => classification.Review(review), "reviewed classification cannot be silently edited again");
        var legacyDirect = new Expense { Date = date, ExpenseCategoryId = category.Id, Amount = 150, Description = "Legacy direct receipt" };
        db.Add(legacyDirect); await db.SaveChangesAsync();
        await classification.Review(new ReviewExpenseViewModel { Id = legacyDirect.Id, Version = Convert.ToBase64String(legacyDirect.Version), AccountingTreatment = ExpenseAccountingTreatment.DirectProduction,
            DocumentId = operation, InventoryBatchId = input.Id, ConfirmIncludedInOperationCost = true, Reference = "legacy/direct", Reason = "Included in saved 300 direct cost" });
        check(await db.Set<ExpenseDirectCostLink>().AnyAsync(x => x.ExpenseId == legacyDirect.Id && x.DocumentId == operation)
            && Total(await reports.Get(Filter()), "نتيجة التشغيل") == 330, "legacy direct review accepts operation input batch and cannot deduct capitalized cost again");
        var concurrentLegacy = new Expense { Date = date, ExpenseCategoryId = category.Id, Amount = 5, Description = "Stale review" };
        db.Add(concurrentLegacy); await db.SaveChangesAsync();
        var stale = new ReviewExpenseViewModel { Id = concurrentLegacy.Id, Version = Convert.ToBase64String(concurrentLegacy.Version), AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Reason = "Stale preview" };
        await Reverse(concurrentLegacy.Id); await reject(() => classification.Review(stale), "review cannot reclassify reversed historical expense");
        var previousMonthEnd = new DateOnly(date.Year, date.Month, 1).AddDays(-1);
        var datedUnknown = new Expense { Date = previousMonthEnd, ExpenseCategoryId = category.Id, Amount = 10, Description = "Unknown previous-period expense" };
        db.Add(datedUnknown); await db.SaveChangesAsync(); await Reverse(datedUnknown.Id);
        var historicalReport = await reports.Get(new ProfitabilityFilter { Section = "Monthly", From = previousMonthEnd, To = previousMonthEnd });
        check(Total(historicalReport, "نتيجة التشغيل") == null && Total(historicalReport, "صافي مصروفات مسجلة غير مصنفة — كل المصنع") == 10,
            "later reversal does not incorrectly finalize an earlier period with unclassified signed expense");
        var spanning = await reports.Get(new ProfitabilityFilter { Section = "Monthly", From = previousMonthEnd, To = date });
        check(spanning.Rows.All(x => x[6].Contains("غير متاح")) && Total(spanning, "نتيجة التشغيل") == 330,
            "cross-month reversal zeroes full-period cost but does not invent finalized results for unresolved individual months");

        async Task<int?> Compete(CreateExpenseViewModel f)
        {
            using var competingScope = services.CreateScope(); var sp = competingScope.ServiceProvider;
            sp.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            try { return await sp.GetRequiredService<ExpenseService>().Create(f); } catch (BusinessException) { return null; }
        }
        var first = Direct(100, "capacity-1"); var second = Direct(100, "capacity-2");
        var winners = await Task.WhenAll(Compete(first), Compete(second));
        check(winners.Count(x => x.HasValue) == 1, "concurrent expenses cannot exceed operation direct-cost evidence capacity");
        var replayPeriod = Form(ExpenseAccountingTreatment.PeriodOperating, 7);
        var replays = await Task.WhenAll(Compete(replayPeriod), Compete(replayPeriod));
        check(replays[0] == replays[1] && replays[0].HasValue, "concurrent same-key classified expenses have one financial effect");
        var beforeReject = await db.Set<Expense>().CountAsync(); var failed = Direct(200, "rollback-capacity");
        await reject(() => expenses.Create(failed), "failed cost classification is rejected atomically");
        check(await db.Set<Expense>().CountAsync() == beforeReject && !await db.Set<FinancialRequest>().AnyAsync(x => x.RequestKey == failed.RequestKey), "failed posting leaves no expense cost link or request registry entry");
        foreach (var batch in await db.Batches.AsNoTracking().ToListAsync()) check(batch.RemainingCost == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Cost), "classified expense fixture inventory cost reconciliation");
    }
}
