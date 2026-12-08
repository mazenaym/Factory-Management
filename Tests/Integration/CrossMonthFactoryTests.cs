using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class CrossMonthFactoryTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection)
        { InitialCatalog = "PlasticFactory_CrossMonth_Test_" + Guid.NewGuid().ToString("N") };
        db.Database.SetConnectionString(cs.ConnectionString);
        var checks = 0;
        void Check(bool ok, string name) { check(ok, "TASK-049 " + name); checks++; }
        async Task Reject(Func<Task> action, string name) { await reject(action, "TASK-049 " + name); checks++; }
        try
        {
            await db.Database.MigrateAsync();
            await Run(db, services, provider, cs.ConnectionString, Check, Reject);
            Console.WriteLine($"TASK-049: {checks} database checks passed; sellable-waste policy scenario BLOCKED (approval required).");
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    internal static async Task Run(ApplicationDbContext db, IServiceProvider services, IServiceProvider provider, string connection,
        Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var september = new DateOnly(2026, 9, 1);
        var october = september.AddMonths(1); var november = october.AddMonths(1); var december = november.AddMonths(1);
        var raw = new Item { Code = "CM-RAW", Name = "شكاير", Stage = MaterialStage.Mixed };
        var finished = new Item { Code = "CM-FIN", Name = "شكاير محببة", Stage = MaterialStage.Granulated };
        var supplier = new Party { Name = "Cross-month supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "Cross-month customer", Kind = PartyKind.Customer };
        var stage = new ProductionStage { Name = "Configured direct production" };
        var category = new ExpenseCategory { Name = "Factory expenses" };
        db.AddRange(raw, finished, supplier, customer, stage, category); await db.SaveChangesAsync();
        var opening = services.GetRequiredService<OpeningInventoryService>();
        var purchases = services.GetRequiredService<PurchaseService>();
        var production = services.GetRequiredService<ProductionService>();
        var sales = services.GetRequiredService<SalesService>();
        var expenses = services.GetRequiredService<ExpenseService>();
        var reports = services.GetRequiredService<ProfitabilityReportService>();
        async Task<InventoryBatch> Batch(int id) => await db.Batches.AsNoTracking().Include(x => x.DocumentLine).SingleAsync(x => x.DocumentLine.DocumentId == id);
        async Task<InventoryBatch> Open(Item item, decimal kg, decimal cost, DateOnly date) => await Batch(await opening.Create(new()
        { ItemId = item.Id, Stage = item.Stage, Quantity = kg, HistoricalCost = cost, Date = date }));
        async Task<InventoryBatch> Buy(Item item, decimal kg, decimal price, DateOnly date) => await Batch(await purchases.Create(new()
        { SupplierId = supplier.Id, Date = date, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price }] }));
        async Task<InventoryBatch> Process(InventoryBatch batch, decimal kg, Item output, DateOnly date, decimal extra = 0) => await Batch(await production.Create(new()
        { Date = date, ProductionStageId = stage.Id, OtherDirectCost = extra, Inputs = [new() { BatchId = batch.Id, Quantity = kg }], Lines = [new() { ItemId = output.Id, Quantity = kg }] }));
        decimal? Total(ProfitabilityReportViewModel report, string label) => report.Totals.Single(x => x.Label == label).Value;
        async Task<ProfitabilityReportViewModel> Monthly(DateOnly from, DateOnly to) => await reports.Get(new() { Section = "Monthly", From = from, To = to });
        async Task CheckStock(int id, decimal kg, decimal cost, string message)
        {
            var batch = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == id);
            check(batch.AvailableKg == kg && batch.RemainingCost == cost, message);
        }
        async Task<string> Snapshot() => JsonSerializer.Serialize(new
        {
            Documents = await db.Documents.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.Total, x.DirectCost, x.Status }).ToListAsync(),
            Batches = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost, x.OriginalCost }).ToListAsync(),
            Lines = await db.Set<MaterialDocumentLine>().CountAsync(), Movements = await db.Set<InventoryTransaction>().CountAsync(),
            Inputs = await db.Set<TransformationInput>().CountAsync(), Origins = await db.Set<BatchOrigin>().CountAsync(),
            Lineage = await db.Set<BatchLineage>().CountAsync(), Requests = await db.Set<FinancialRequest>().CountAsync(),
            Ledger = await db.Set<LedgerEntry>().CountAsync(), Payments = await db.Set<PartyPayment>().CountAsync(),
            Expenses = await db.Set<Expense>().CountAsync(), Links = await db.Set<ExpenseDirectCostLink>().CountAsync()
        });
        async Task Reconcile(int id)
        {
            var document = await db.Documents.AsNoTracking().SingleAsync(x => x.Id == id);
            var inputCost = await db.Set<TransformationInput>().Where(x => x.DocumentId == id).SumAsync(x => x.Cost);
            var outputs = await db.Batches.AsNoTracking().Where(x => x.DocumentLine.DocumentId == id).ToListAsync();
            var movements = await db.Set<InventoryTransaction>().AsNoTracking().Where(x => x.DocumentId == id).ToListAsync();
            check(inputCost + document.DirectCost == outputs.Sum(x => x.OriginalCost)
                && -movements.Where(x => x.Quantity < 0).Sum(x => x.Cost) == inputCost
                && movements.Where(x => x.Quantity > 0).Sum(x => x.Cost) == outputs.Sum(x => x.OriginalCost), "operation inventory cost reconciliation " + id);
            check(document.InputKg == outputs.Sum(x => x.OriginalKg) + document.WasteKg, "operation mass reconciliation " + id);
            foreach (var output in outputs)
            {
                check(await db.Set<BatchOrigin>().Where(x => x.BatchId == output.Id).SumAsync(x => x.Quantity) == output.OriginalKg
                    && await db.Set<BatchLineage>().Where(x => x.ChildBatchId == output.Id).SumAsync(x => x.OutputKgAttributed) == output.OriginalKg,
                    "root and immediate lineage conserve output " + output.Id);
            }
        }

        // Exact user-approved scenario. All values below are independent expected amounts.
        var openForm = new CreateOpeningInventoryViewModel { Date = september, ItemId = raw.Id, Stage = raw.Stage, Quantity = 1000, HistoricalCost = 8000 };
        var openId = await opening.Create(openForm); var old = await Batch(openId);
        check(old.Date == september && old.OriginalCost == 8000 && old.OriginalKg == 1000, "September historical 1000 KG at 8 survives posting");
        check(await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == openId) == 1
            && await db.Set<LedgerEntry>().CountAsync() == 0 && await db.Set<PartyPayment>().CountAsync() == 0
            && await db.Set<Expense>().CountAsync() == 0 && await db.Documents.CountAsync(x => x.Kind == DocumentKind.Purchase) == 0,
            "opening is one receipt with no purchase payable payment or expense");
        var a = await Buy(raw, 1000, 5, october); var b = await Buy(raw, 1000, 10, october.AddDays(1));
        check(await db.Batches.SumAsync(x => x.AvailableKg) == 3000 && await db.Batches.SumAsync(x => x.RemainingCost) == 23000,
            "October available inputs reconcile to 3000 KG and 23000 EGP");
        check(await db.Documents.Where(x => x.Kind == DocumentKind.Purchase).SumAsync(x => x.Total) == 15000
            && await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount) == 15000,
            "opening cost excluded from October purchases and supplier payable");
        var octoberReport = await Monthly(october, november.AddDays(-1));
        check(Total(octoberReport, "إيراد البيع") == 0 && Total(octoberReport, "تكلفة البضاعة المباعة") == 0 && Total(octoberReport, "مجمل الربح") == 0,
            "unsold October purchases do not become monthly COGS");
        var operationForm = new CreateProductionViewModel
        {
            Date = november, ProductionStageId = stage.Id, OtherDirectCost = 3000,
            Inputs = [new() { BatchId = old.Id, Quantity = 1000 }, new() { BatchId = a.Id, Quantity = 1000 }, new() { BatchId = b.Id, Quantity = 1000 }],
            Lines = [new() { ItemId = finished.Id, Quantity = 2600 }], WasteKg = 400, WasteReason = "Discarded contamination"
        };
        var operationId = await production.Create(operationForm); var output = await Batch(operationId);
        var inputs = await db.Set<TransformationInput>().AsNoTracking().Where(x => x.DocumentId == operationId).ToListAsync();
        check(inputs.Count == 3 && inputs.Single(x => x.BatchId == old.Id).Cost == 8000
            && inputs.Single(x => x.BatchId == a.Id).Cost == 5000 && inputs.Single(x => x.BatchId == b.Id).Cost == 10000,
            "mixed November input costs retain each opening and purchase identity");
        await CheckStock(old.Id, 0, 0, "opening fully consumed without stranded cost");
        await CheckStock(a.Id, 0, 0, "purchase A fully consumed without stranded cost");
        await CheckStock(b.Id, 0, 0, "purchase B fully consumed without stranded cost");
        check(output.OriginalKg == 2600 && output.OriginalCost == 26000 && output.OriginalCost / output.OriginalKg == 10,
            "finished output carries 26000 at 10 EGP/KG");
        check(await db.Batches.CountAsync(x => x.DocumentLine.DocumentId == operationId) == 1
            && await db.Set<InventoryTransaction>().Where(x => x.DocumentId == operationId && x.Quantity > 0).SumAsync(x => x.Cost) == 26000,
            "discarded 400 KG creates no valued inventory receipt");
        var lineage = await db.Set<BatchLineage>().AsNoTracking().Where(x => x.ChildBatchId == output.Id).OrderBy(x => x.ParentBatchId).ToListAsync();
        var origins = await db.Set<BatchOrigin>().AsNoTracking().Where(x => x.BatchId == output.Id).OrderBy(x => x.SourceBatchId).ToListAsync();
        check(lineage.Select(x => x.ParentBatchId).SequenceEqual(new[] { old.Id, a.Id, b.Id }) && lineage.All(x => x.Method == "Proportional")
            && lineage.Select(x => x.OutputKgAttributed).SequenceEqual(new[] { 866.666666m, 866.666666m, 866.666668m }),
            "three-source proportional estimate retains deterministic KG residual");
        check(origins.Select(x => x.Quantity).SequenceEqual(new[] { 866.666666m, 866.666666m, 866.666668m }), "root quantities match immediate mixed ancestry");
        await Reconcile(operationId);
        var directForm = new CreateExpenseViewModel { Date = november, CategoryId = category.Id, Name = "Paid production fee already included", Amount = 3000,
            AccountingTreatment = ExpenseAccountingTreatment.DirectProduction, DocumentId = operationId, InventoryBatchId = output.Id,
            Reference = "CM-DIRECT-3000", ConfirmIncludedInOperationCost = true };
        var directId = await expenses.Create(directForm);
        await CheckStock(output.Id, 2600, 26000, "documenting paid direct expense does not capitalize 3000 twice");
        var beforeReplay = await Snapshot();
        check(await opening.Create(openForm) == openId && await production.Create(operationForm) == operationId && await expenses.Create(directForm) == directId
            && await Snapshot() == beforeReplay, "cross-month opening operation and direct expense replays preserve all persisted state");
        var firstForm = new CreateSaleViewModel { Date = november.AddDays(1), CustomerId = customer.Id,
            Lines = [new() { ItemId = finished.Id, Quantity = 1000, UnitPrice = 14 }] };
        var firstSale = await sales.Create(firstForm);
        async Task CheckSale(int id, decimal revenue, string message)
        {
            var allocation = await db.Set<SalesBatchAllocation>().AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == id);
            var document = await db.Documents.AsNoTracking().SingleAsync(x => x.Id == id);
            check(allocation.BatchId == output.Id && allocation.Quantity == 1000 && allocation.Cost == 10000 && allocation.UnitCost == 10
                && document.Total == revenue && document.Total - allocation.Cost == revenue - 10000, message);
        }
        await CheckSale(firstSale, 14000, "November persisted FIFO allocation gives revenue 14000 COGS 10000 profit 4000");
        await CheckStock(output.Id, 1600, 16000, "November partial sale leaves 1600 KG valued 16000");
        var novReport = await Monthly(november, december.AddDays(-1));
        check(Total(novReport, "إيراد البيع") == 14000 && Total(novReport, "تكلفة البضاعة المباعة") == 10000
            && Total(novReport, "مجمل الربح") == 4000 && Total(novReport, "نتيجة التشغيل") == 4000,
            "November report deducts carried direct expense through COGS once");
        var secondForm = new CreateSaleViewModel { Date = december, CustomerId = customer.Id,
            Lines = [new() { ItemId = finished.Id, Quantity = 1000, UnitPrice = 13, Allocations = [new() { BatchId = output.Id, Quantity = 1000 }] }] };
        var secondSale = await sales.Create(secondForm);
        await CheckSale(secondSale, 13000, "December persisted manual allocation gives revenue 13000 COGS 10000 profit 3000");
        await CheckStock(output.Id, 600, 6000, "December partial sale leaves 600 KG valued 6000");
        var decReport = await Monthly(december, december.AddMonths(1).AddDays(-1));
        check(Total(decReport, "إيراد البيع") == 13000 && Total(decReport, "تكلفة البضاعة المباعة") == 10000
            && Total(decReport, "مجمل الربح") == 3000 && Total(decReport, "نتيجة التشغيل") == 3000,
            "December price change does not change historical COGS");
        var saleIds = new[] { firstSale, secondSale }; var sourceIds = new[] { old.Id, a.Id, b.Id };
        var original = await db.Batches.Where(x => sourceIds.Contains(x.Id)).SumAsync(x => x.OriginalCost);
        var directCost = await db.Documents.Where(x => x.Id == operationId).Select(x => x.DirectCost).SingleAsync();
        var cogs = await db.Set<SalesBatchAllocation>().Where(x => saleIds.Contains(x.DocumentLine.DocumentId)).SumAsync(x => x.Cost);
        var revenue = await db.Documents.Where(x => saleIds.Contains(x.Id)).SumAsync(x => x.Total);
        var value = await db.Batches.Where(x => x.Id == output.Id).Select(x => x.RemainingCost).SingleAsync();
        check(original == 23000 && directCost == 3000 && original + directCost == 26000 && cogs == 20000 && value == 6000
            && original + directCost == cogs + value && revenue == 27000 && revenue - cogs == 7000, "final seven-amount reconciliation matches approved scenario exactly");
        var full = await Monthly(september, december.AddMonths(1).AddDays(-1));
        check(Total(full, "إيراد البيع") == 27000 && Total(full, "تكلفة البضاعة المباعة") == 20000 && Total(full, "مجمل الربح") == 7000
            && Total(novReport, "مجمل الربح") + Total(decReport, "مجمل الربح") == Total(full, "مجمل الربح"), "monthly and full-period reports reconcile to saved sales");
        check(Total(full, "ذمم الموردين حتى تاريخ النهاية") == 15000 && Total(full, "ذمم العملاء حتى تاريخ النهاية") == 27000
            && Total(full, "صافي التحصيل — نقد/بنك/شيك مصروف") == 0, "payables receivables and zero collections reconcile independently of profit");
        var sourceReport = await reports.Get(new() { Section = "Source", From = september, To = december.AddMonths(1).AddDays(-1) });
        check(sourceReport.Rows.Count == 3 && Total(sourceReport, "إيراد البيع") == 27000 && Total(sourceReport, "تكلفة البضاعة المباعة") == 20000
            && Total(sourceReport, "مجمل الربح") == 7000 && sourceReport.Notices.Any(x => x.Contains("تقدير محاسبي")),
            "estimated source contributions reconcile to actual sales and identify estimation");
        decimal Cell(string text) => decimal.Parse(text, CultureInfo.CurrentCulture);
        check(sourceReport.Rows.Sum(x => Cell(x[6])) == 600 && sourceReport.Rows.Sum(x => Cell(x[11])) == 6000
            && sourceReport.Rows.All(x => x[12].Contains("جزئية")), "partially sold source batches separate remaining downstream inventory from realized profit");
        var priceReport = await reports.Get(new() { Section = "Prices", ItemId = raw.Id, From = october, To = october.AddMonths(1).AddDays(-1) });
        check(Total(priceReport, "شراء كجم") == 2000 && Total(priceReport, "قيمة مشتريات الفترة") == 15000
            && Cell(priceReport.Rows.Single()[4]) == 7.5m && priceReport.Rows.Single()[6] == "—", "raw weighted purchase price excludes opening and finished selling prices");
        var finishedPrices = await reports.Get(new() { Section = "Prices", ItemId = finished.Id, From = november, To = december.AddMonths(1).AddDays(-1) });
        check(finishedPrices.Rows.Count == 2 && Cell(finishedPrices.Rows[0][6]) == 14 && Cell(finishedPrices.Rows[1][6]) == 13
            && finishedPrices.Rows.All(x => Cell(x[7]) == 10), "same-stage monthly selling price changes retain historical COGS per KG");
        beforeReplay = await Snapshot();
        check(await sales.Create(firstForm) == firstSale && await sales.Create(secondForm) == secondSale && await Snapshot() == beforeReplay,
            "sales replay across months cannot double-consume stock cost or receivables");
        await reject(() => services.GetRequiredService<CancellationService>().Cancel(operationId, "Consumed descendants"), "cannot reverse production consumed by later sales");
        check(await Snapshot() == beforeReplay, "failed dependent reversal preserves historical operation and sale state");

        // Classified period cost is deducted once; shared manufacturing overhead is disclosed, not guessed.
        var periodForm = new CreateExpenseViewModel { Date = november, CategoryId = category.Id, Name = "Administration", Amount = 200, AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating };
        var periodId = await expenses.Create(periodForm);
        check(await expenses.Create(periodForm) == periodId && Total(await Monthly(november, december.AddDays(-1)), "نتيجة التشغيل") == 3800,
            "period expense replay deducts 200 once from November operating result");
        var overheadId = await expenses.Create(new() { Date = november, CategoryId = category.Id, Name = "Shared electricity", Amount = 300, AccountingTreatment = ExpenseAccountingTreatment.SharedProductionOverhead });
        var overhead = await db.Set<Expense>().AsNoTracking().SingleAsync(x => x.Id == overheadId);
        var withOverhead = await Monthly(november, december.AddDays(-1));
        check(overhead.AllocationStatus == ExpenseAllocationStatus.Unallocated && Total(withOverhead, "نتيجة التشغيل") == null
            && Total(withOverhead, "مصروف تصنيع عام غير موزع بالفترة — كل المصنع") == 300 && Total(withOverhead, "مجمل الربح") == 4000,
            "unapproved shared overhead disclosed and operating result withheld without changing gross profit");
        await CheckStock(output.Id, 600, 6000, "period and shared expenses leave finished inventory value intact");
        async Task<string> History() => JsonSerializer.Serialize(new
        {
            Original = await db.Batches.AsNoTracking().Where(x => sourceIds.Contains(x.Id) || x.Id == output.Id).OrderBy(x => x.Id).Select(x => new { x.Id, x.Date, x.OriginalKg, x.OriginalCost }).ToListAsync(),
            Inputs = await db.Set<TransformationInput>().AsNoTracking().Where(x => x.DocumentId == operationId).OrderBy(x => x.Id).Select(x => new { x.Id, x.BatchId, x.Quantity, x.Cost }).ToListAsync(),
            Sales = await db.Set<SalesBatchAllocation>().AsNoTracking().Where(x => saleIds.Contains(x.DocumentLine.DocumentId)).OrderBy(x => x.Id).Select(x => new { x.Id, x.Quantity, x.Cost, x.UnitCost }).ToListAsync()
        });
        var history = await History(); await Buy(raw, 100, 99, december.AddDays(1));
        check(await History() == history, "later purchase at 99 does not revalue opening production or either historical sale");

        // Separate items keep the exact scenario above independent of the additional fixtures.
        var partialRaw = new Item { Code = "CM-P", Name = "Partial mixed" };
        var sorted = new Item { Code = "CM-S", Name = "Sorted", Stage = MaterialStage.SortedRaw };
        var crushed = new Item { Code = "CM-C", Name = "Crushed", Stage = MaterialStage.Crushed };
        var partialFinished = new Item { Code = "CM-PF", Name = "Partial finished", Stage = MaterialStage.Granulated };
        db.AddRange(partialRaw, sorted, crushed, partialFinished); await db.SaveChangesAsync();
        var partialOld = await Open(partialRaw, 1000, 8000, september);
        var partialNew = await Buy(partialRaw, 1000, 10, october);
        var sortId = await services.GetRequiredService<SortingService>().Create(new() { Date = november, OtherDirectCost = 200,
            Inputs = [new() { BatchId = partialOld.Id, Quantity = 400 }, new() { BatchId = partialNew.Id, Quantity = 100 }],
            Lines = [new() { ItemId = sorted.Id, Quantity = 500 }] });
        var sortedBatch = await Batch(sortId);
        await CheckStock(partialOld.Id, 600, 4800, "partial November processing preserves 600 old KG at 4800");
        await CheckStock(partialNew.Id, 900, 9000, "partial November mixing preserves 900 new KG at 9000");
        check(sortedBatch.OriginalCost == 4400
            && await db.Set<BatchOrigin>().Where(x => x.BatchId == sortedBatch.Id && x.SourceBatchId == partialOld.Id).Select(x => x.Quantity).SingleAsync() == 400,
            "unequal old/new input mix preserves 4-to-1 ancestry and sorting direct cost once");
        var crush = await Process(sortedBatch, 500, crushed, december, 300);
        var gran = await Process(crush, 250, partialFinished, december.AddDays(1), 150);
        await CheckStock(crush.Id, 250, 2350, "partial granulation preserves WIP quantity and carried cost");
        check(crush.OriginalCost == 4700 && gran.OriginalCost == 2500
            && await db.Set<BatchOrigin>().Where(x => x.BatchId == gran.Id && x.SourceBatchId == partialOld.Id).Select(x => x.Quantity).SingleAsync() == 200
            && await db.Set<BatchOrigin>().Where(x => x.BatchId == gran.Id && x.SourceBatchId == partialNew.Id).Select(x => x.Quantity).SingleAsync() == 50,
            "sorting crushing and partial granulation propagate costs and root ancestry across months");
        await Reconcile(sortId); await Reconcile(crush.DocumentLine.DocumentId); await Reconcile(gran.DocumentLine.DocumentId);
        var late = await Process(partialOld, 100, sorted, december.AddDays(2));
        await CheckStock(partialOld.Id, 500, 4000, "same opening batch processed again in December retains actual remaining unit cost");
        check(late.OriginalCost == 800, "December partial operation consumes only its 100 KG historical cost");
        await Reconcile(late.DocumentLine.DocumentId);

        // Failure AFTER a first output has been flushed to SQL must roll back the whole operation.
        var faultItem = new Item { Code = "CM-FAULT", Name = "SQL fault output" }; db.Add(faultItem); await db.SaveChangesAsync();
        var failureInput = await Open(partialRaw, 10, 80, october);
        var failureForm = new CreateProductionViewModel { Date = december, ProductionStageId = stage.Id, OtherDirectCost = 20,
            Inputs = [new() { BatchId = failureInput.Id, Quantity = 10 }],
            Lines = [new() { ItemId = sorted.Id, Quantity = 4 }, new() { ItemId = faultItem.Id, Quantity = 6 }] };
        var beforeFailure = await Snapshot();
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @ddl nvarchar(max) = N'ALTER TABLE [Batches] ADD CONSTRAINT [CK_Task049_TestFault] CHECK ([ItemId] <> ' + CONVERT(nvarchar(20), {faultItem.Id}) + N')'; EXEC sys.sp_executesql @ddl;");
        try
        {
            var failed = false;
            try { await production.Create(failureForm); } catch (DbUpdateException) { failed = true; }
            check(failed && await Snapshot() == beforeFailure, "SQL failure after first output rolls back inventory costs lineage finance and request key");
        }
        finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE [Batches] DROP CONSTRAINT [CK_Task049_TestFault]"); }
        var recovered = await production.Create(failureForm);
        check(await production.Create(failureForm) == recovered, "failed operation key is reusable and recovered posting remains idempotent");
        await Reconcile(recovered);

        // Repeated fractional processing and sales across months leave no final residual drift.
        var tiny = await Open(partialRaw, 3, .01m, september);
        var tinyOutputs = new List<InventoryBatch>();
        foreach (var date in new[] { october, november, december }) tinyOutputs.Add(await Process(tiny, 1, partialFinished, date));
        check(tinyOutputs.Select(x => x.OriginalCost).SequenceEqual(new[] { .003333m, .003333m, .003334m }), "cross-month consumed cost residual deterministically reaches final operation");
        await CheckStock(tiny.Id, 0, 0, "fractional source exhausted without residual inventory cost");
        var tinySaleIds = new List<int>();
        foreach (var batch in tinyOutputs)
            tinySaleIds.Add(await sales.Create(new() { Date = batch.Date, CustomerId = customer.Id,
                Lines = [new() { ItemId = partialFinished.Id, Quantity = 1, UnitPrice = 1, Allocations = [new() { BatchId = batch.Id, Quantity = 1 }] }] }));
        check(await db.Set<SalesBatchAllocation>().Where(x => tinySaleIds.Contains(x.DocumentLine.DocumentId)).SumAsync(x => x.Cost) == .01m
            && await db.Batches.Where(x => tinyOutputs.Select(b => b.Id).Contains(x.Id)).SumAsync(x => x.RemainingCost) == 0,
            "fractional COGS across three months conserves exact original cost");

        // Cross-workflow competition: sale and production each request 80 of the same 100 KG.
        var racing = await Open(partialRaw, 100, 800, september);
        async Task<int?> Compete(bool sale)
        {
            using var racingScope = provider.CreateScope(); var sp = racingScope.ServiceProvider;
            sp.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(connection);
            try
            {
                if (sale) return await sp.GetRequiredService<SalesService>().Create(new() { Date = december, CustomerId = customer.Id,
                    Lines = [new() { ItemId = partialRaw.Id, Quantity = 80, UnitPrice = 12, Allocations = [new() { BatchId = racing.Id, Quantity = 80 }] }] });
                return await sp.GetRequiredService<ProductionService>().Create(new() { Date = december, ProductionStageId = stage.Id,
                    Inputs = [new() { BatchId = racing.Id, Quantity = 80 }], Lines = [new() { ItemId = sorted.Id, Quantity = 80 }] });
            }
            catch (BusinessException) { return null; }
        }
        var race = await Task.WhenAll(Compete(true), Compete(false)); db.ChangeTracker.Clear();
        check(race.Count(x => x.HasValue) == 1, "concurrent sale and production cannot consume shared inventory twice");
        await CheckStock(racing.Id, 20, 160, "concurrent winner preserves exact unsold/unprocessed remaining cost");
        check(await db.Set<InventoryTransaction>().CountAsync(x => x.BatchId == racing.Id && x.Quantity < 0) == 1,
            "concurrent loser leaves no inventory consumption");

        // Final persisted invariants across ALL fixtures, not just the numeric example.
        var batches = await db.Batches.AsNoTracking().ToListAsync();
        var movementsAll = await db.Set<InventoryTransaction>().AsNoTracking().ToListAsync();
        check(batches.All(x => x.AvailableKg >= 0 && x.RemainingCost >= 0 && (x.AvailableKg != 0 || x.RemainingCost == 0)), "no negative or stranded inventory in final database");
        foreach (var batch in batches)
            check(batch.AvailableKg == movementsAll.Where(x => x.BatchId == batch.Id).Sum(x => x.Quantity)
                && batch.RemainingCost == movementsAll.Where(x => x.BatchId == batch.Id).Sum(x => x.Cost), "persisted stock ledger quantity/value reconciliation " + batch.Id);
        var documents = await db.Documents.AsNoTracking().ToListAsync();
        var ledger = await db.Set<LedgerEntry>().AsNoTracking().ToListAsync();
        var allocations = await db.Set<SalesBatchAllocation>().AsNoTracking().Include(x => x.DocumentLine).ToListAsync();
        var allInputs = await db.Set<TransformationInput>().AsNoTracking().ToListAsync();
        var allOrigins = await db.Set<BatchOrigin>().AsNoTracking().ToListAsync();
        var allLineage = await db.Set<BatchLineage>().AsNoTracking().ToListAsync();
        var lineDocuments = await db.Set<MaterialDocumentLine>().AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.DocumentId);
        var sourceDocuments = documents.Where(x => x.Kind is DocumentKind.Purchase or DocumentKind.OpeningBalance).Select(x => x.Id).ToHashSet();
        var operations = documents.Where(x => x.Kind is DocumentKind.Sorting or DocumentKind.Production).ToList();
        check(batches.Where(x => sourceDocuments.Contains(lineDocuments[x.DocumentLineId])).Sum(x => x.OriginalCost)
            + operations.Sum(x => x.DirectCost) == allocations.Sum(x => x.Cost) + batches.Sum(x => x.RemainingCost),
            "whole fixture original receipt cost plus direct costs equals COGS plus remaining value");
        check(operations.All(d => allInputs.Where(x => x.DocumentId == d.Id).Sum(x => x.Cost) + d.DirectCost
            == movementsAll.Where(x => x.DocumentId == d.Id && x.Quantity > 0).Sum(x => x.Cost)),
            "every posted stage including fractional and concurrent winner reconciles carried cost");
        check(batches.All(b => allOrigins.Where(x => x.BatchId == b.Id).Sum(x => x.Quantity) == b.OriginalKg)
            && allLineage.GroupBy(x => x.ChildBatchId).All(g => g.Sum(x => x.OutputKgAttributed) == batches.Single(x => x.Id == g.Key).OriginalKg)
            && allLineage.All(l => allInputs.Any(i => i.BatchId == l.ParentBatchId
                && movementsAll.Any(m => m.BatchId == l.ChildBatchId && m.DocumentId == i.DocumentId && m.Quantity > 0))),
            "all batch roots and lineage reconcile and point to actual operation inputs");
        check(allocations.GroupBy(x => x.DocumentLine.DocumentId).All(g => g.Sum(x => x.Cost)
            == -movementsAll.Where(x => x.DocumentId == g.Key && x.Quantity < 0).Sum(x => x.Cost))
            && allocations.GroupBy(x => x.DocumentLineId).All(g => g.Sum(x => x.Quantity) == g.First().DocumentLine.Quantity),
            "every sale allocation quantity and COGS reconciles to persisted sale lines and stock movements");
        check(ledger.Count == documents.Count(x => x.Kind is DocumentKind.Purchase or DocumentKind.Sale)
            && documents.Where(x => x.Kind is DocumentKind.Purchase or DocumentKind.Sale).All(x => ledger.Count(l => l.DocumentId == x.Id && l.PartyId == x.PartyId && l.Amount == x.Total && l.Date == x.Date) == 1),
            "each unpaid purchase/sale has exactly one matching dated party obligation");
        check(await db.Set<PartyPayment>().CountAsync() == 0 && ledger.All(x => documents.Single(d => d.Id == x.DocumentId).Kind is DocumentKind.Purchase or DocumentKind.Sale),
            "opening production and paid expenses do not fabricate party entries or collections");
        check(await History() == history, "all supplemental processing expenses races and reports preserve main historical costs");
    }
}
