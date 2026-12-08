using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class SalesCogsTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 1);
        var finished = new Item { Code = "COGS-EX", Name = "COGS example", Stage = MaterialStage.Granulated };
        var tie = new Item { Code = "COGS-TIE", Name = "COGS date ordering", Stage = MaterialStage.Granulated };
        var manual = new Item { Code = "COGS-MAN", Name = "COGS manual", Stage = MaterialStage.Granulated };
        var fractional = new Item { Code = "COGS-FRAC", Name = "COGS residual", Stage = MaterialStage.Granulated };
        var filtered = new Item { Code = "COGS-FILTER", Name = "Same report name", Stage = MaterialStage.Granulated };
        var other = new Item { Code = "COGS-OTHER", Name = "Same report name", Stage = MaterialStage.Granulated };
        var racing = new Item { Code = "COGS-RACE", Name = "COGS race", Stage = MaterialStage.Granulated };
        var produced = new Item { Code = "COGS-OUTPUT", Name = "COGS dependent production", Stage = MaterialStage.Granulated };
        var customer = new Party { Name = "COGS customer", Kind = PartyKind.Customer };
        var reportCustomer = new Party { Name = "COGS report customer", Kind = PartyKind.Customer };
        var supplier = new Party { Name = "COGS price supplier", Kind = PartyKind.Supplier };
        var stage = new ProductionStage { Name = "COGS alternative stage" };
        db.AddRange(finished, tie, manual, fractional, filtered, other, racing, produced, customer, reportCustomer, supplier, stage);
        await db.SaveChangesAsync();
        var sales = services.GetRequiredService<SalesService>();
        var documents = services.GetRequiredService<DocumentReadService>();
        var reports = services.GetRequiredService<ReportService>();
        var cancel = services.GetRequiredService<CancellationService>();

        async Task<InventoryBatch> Open(Item item, decimal kg, decimal cost, DateOnly? effectiveDate = null)
        {
            var id = await services.GetRequiredService<OpeningInventoryService>().Create(new CreateOpeningInventoryViewModel
            { ItemId = item.Id, Stage = item.Stage, Quantity = kg, HistoricalCost = cost, Date = effectiveDate ?? date.AddMonths(-1) });
            return await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == id);
        }
        CreateSaleViewModel Form(Item item, decimal kg, decimal price, DateOnly saleDate, params BatchAllocationViewModel[] allocations) => new()
        {
            CustomerId = customer.Id, Date = saleDate,
            Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price, Allocations = allocations.ToList() }]
        };
        async Task<SaleCostSummaryViewModel> Summary(int id)
        {
            var doc = (await documents.Details(id, DocumentKind.Sale))!;
            return new() { Revenue = doc.Total, CostOfGoodsSold = doc.Lines.SelectMany(x => x.Allocations).Sum(x => x.Cost) };
        }
        async Task<List<SalesBatchAllocation>> Allocations(int id) => await db.Set<SalesBatchAllocation>().AsNoTracking()
            .Where(x => x.DocumentLine.DocumentId == id).OrderBy(x => x.Id).ToListAsync();

        var a = await Open(finished, 100, 1000, date.AddMonths(-2));
        var b = await Open(finished, 100, 1200, date.AddMonths(-1));
        var example = Form(finished, 150, 15, date.AddDays(14));
        var id = await sales.Create(example);
        var allocations = await Allocations(id);
        check(allocations.Count == 2 && allocations[0].BatchId == a.Id && allocations[0].Quantity == 100 && allocations[0].Cost == 1000 && allocations[0].UnitCost == 10
            && allocations[1].BatchId == b.Id && allocations[1].Quantity == 50 && allocations[1].Cost == 600 && allocations[1].UnitCost == 12,
            "COGS FIFO example persists batch quantities costs and unit-cost snapshots");
        var exampleSummary = await Summary(id);
        check(exampleSummary.Revenue == 2250 && exampleSummary.CostOfGoodsSold == 1600 && exampleSummary.GrossProfit == 650
            && exampleSummary.GrossMarginPercentage == 650m / 2250m * 100, "COGS example revenue 2250 minus cost 1600 equals gross profit 650");
        var remainder = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == b.Id);
        check(remainder.AvailableKg == 50 && remainder.RemainingCost == 600, "COGS partial FIFO preserves unsold 50 KG value 600");
        check(await db.Set<InventoryTransaction>().Where(x => x.DocumentId == id && !x.IsReversal).SumAsync(x => x.Cost) == -1600,
            "COGS exactly equals negative sale stock cost movements");
        var beforeReplay = await Snapshot(db);
        check(await sales.Create(example) == id && await Snapshot(db) == beforeReplay, "COGS duplicate sale cannot duplicate consumption or snapshots");
        example.Lines[0].UnitPrice = 16;
        await reject(() => sales.Create(example), "COGS replay with changed selling price rejected");
        example.Lines[0].UnitPrice = 15;

        var november = await sales.Create(Form(finished, 20, 20, date.AddMonths(1)));
        var december = await sales.Create(Form(finished, 30, 22, date.AddMonths(2)));
        check((await Summary(november)).CostOfGoodsSold == 240 && (await Summary(december)).CostOfGoodsSold == 360
            && (await Summary(id)).CostOfGoodsSold == 1600, "COGS partial sales across three months retain historical costs");
        check(await db.Batches.Where(x => x.Id == a.Id || x.Id == b.Id).SumAsync(x => x.RemainingCost) == 0
            && await db.Set<SalesBatchAllocation>().Where(x => x.BatchId == a.Id || x.BatchId == b.Id).SumAsync(x => x.Cost) == 2200,
            "COGS sold allocations plus unsold value conserve both original batch costs");
        var historical = await SnapshotAllocations(db, new[] { id, november, december });
        await services.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel
        {
            Date = date.AddMonths(3), SupplierId = supplier.Id,
            Lines = [new() { ItemId = finished.Id, Quantity = 100, UnitPrice = 99 }]
        });
        check(await SnapshotAllocations(db, new[] { id, november, december }) == historical, "later purchase price 99 does not revalue sale COGS or unit snapshots");
        var octoberReport = await reports.Get("Sale", date, date.AddMonths(1).AddDays(-1), 1, itemId: finished.Id);
        check(octoberReport.Rows.Single()[4] == 2250m.ToDisplayNumber() && octoberReport.Rows.Single()[5] == 1600m.ToDisplayNumber()
            && octoberReport.Rows.Single()[6] == 650m.ToDisplayNumber() && octoberReport.Rows.Single()[7] == 28.89m.ToDisplayNumber(),
            "authorized sales report uses persisted COGS and revenue-based margin");
        var allMonths = await reports.Get("Sale", date, date.AddMonths(3).AddDays(-1), 1, itemId: finished.Id);
        check(allMonths.SalesSummary!.Revenue == 3310 && allMonths.SalesSummary.CostOfGoodsSold == 2200 && allMonths.SalesSummary.GrossProfit == 1110,
            "cross-month sale report sums sold costs rather than monthly purchases");
        var noSales = await reports.Get("Sale", date.AddMonths(3), date.AddMonths(4).AddDays(-1), 1, itemId: finished.Id);
        check(noSales.Rows.Count == 0 && noSales.SalesSummary!.Revenue == 0 && noSales.SalesSummary.CostOfGoodsSold == 0
            && noSales.SalesSummary.GrossMarginPercentage == null, "purchase-only month creates no sale COGS or artificial margin");

        var laterId = await Open(tie, 10, 200, date);
        var earlier = await Open(tie, 10, 100, date.AddDays(-1));
        var sameDate = await Open(tie, 10, 300, date);
        var future = await Open(tie, 10, 400, date.AddDays(1));
        var ordered = await sales.Create(Form(tie, 25, 50, date));
        var order = await Allocations(ordered);
        check(order.Select(x => x.BatchId).SequenceEqual(new[] { earlier.Id, laterId.Id, sameDate.Id })
            && order.Select(x => x.Quantity).SequenceEqual(new[] { 10m, 10m, 5m }),
            "FIFO uses business date then stable ID regardless of insertion order and excludes future stock");
        check((await Summary(ordered)).CostOfGoodsSold == 450, "FIFO price differences follow actual selected batches");

        var cheap = await Open(manual, 10, 100);
        var expensive = await Open(manual, 10, 200);
        var selected = await sales.Create(Form(manual, 4, 30, date, new BatchAllocationViewModel { BatchId = expensive.Id, Quantity = 4 }));
        check((await Allocations(selected)).Single().UnitCost == 20 && (await Summary(selected)).CostOfGoodsSold == 80
            && await db.Batches.Where(x => x.Id == cheap.Id).Select(x => x.RemainingCost).SingleAsync() == 100,
            "manual batch selection uses its own cost and leaves FIFO candidate untouched");
        var invalidBefore = await Snapshot(db);
        await reject(() => sales.Create(Form(manual, 1, 30, date, new BatchAllocationViewModel { BatchId = expensive.Id, Quantity = 2 })), "manual allocation total mismatch rejected");
        await reject(() => sales.Create(Form(manual, 2, 30, date, new BatchAllocationViewModel { BatchId = cheap.Id, Quantity = 1 }, new BatchAllocationViewModel { BatchId = cheap.Id, Quantity = 1 })), "duplicate manual batch in line rejected");
        await reject(() => sales.Create(Form(manual, 1, 30, date, new BatchAllocationViewModel { BatchId = earlier.Id, Quantity = 1 })), "wrong-material manual batch rejected");
        await reject(() => sales.Create(Form(tie, 1, 50, date, new BatchAllocationViewModel { BatchId = future.Id, Quantity = 1 })), "future manual batch rejected");
        check(await Snapshot(db) == invalidBefore, "invalid allocations cannot change inventory COGS financial entries or request keys");
        var repeatedLines = new CreateSaleViewModel
        {
            CustomerId = customer.Id, Date = date,
            Lines = [new() { ItemId = manual.Id, Quantity = 8, UnitPrice = 30 }, new() { ItemId = manual.Id, Quantity = 4, UnitPrice = 40 }]
        };
        var repeatedId = await sales.Create(repeatedLines);
        var repeatedDoc = (await documents.Details(repeatedId, DocumentKind.Sale))!;
        check(repeatedDoc.Lines.All(x => x.Allocations.Sum(a => a.Quantity) == x.Quantity)
            && (await Summary(repeatedId)).CostOfGoodsSold == 140, "multiple same-material sale lines preserve their own allocations and costs");

        var fractions = await Open(fractional, 3, 10);
        var fractionSales = new List<int>();
        for (var month = 0; month < 3; month++)
            fractionSales.Add(await sales.Create(Form(fractional, 1, 5, date.AddMonths(month), new BatchAllocationViewModel { BatchId = fractions.Id, Quantity = 1 })));
        var fractionCosts = new List<decimal>();
        foreach (var fractionId in fractionSales) fractionCosts.Add((await Summary(fractionId)).CostOfGoodsSold);
        check(fractionCosts.SequenceEqual(new[] { 3.333333m, 3.333333m, 3.333334m }) && fractionCosts.Sum() == 10,
            "final partial sale takes exact residual with no COGS drift");
        check((await Allocations(fractionSales[2])).Single().UnitCost == 3.333334m,
            "unit-cost snapshot reflects historical allocation including final residual");

        var zero = await Open(fractional, 1, 0);
        var zeroSale = await sales.Create(Form(fractional, 1, 0, date, new BatchAllocationViewModel { BatchId = zero.Id, Quantity = 1 }));
        check((await Summary(zeroSale)).GrossProfit == 0 && (await Summary(zeroSale)).GrossMarginPercentage == null
            && (await Allocations(zeroSale)).Single().UnitCost == 0, "zero revenue and known zero cost preserve undefined margin");
        var lossBatch = await Open(fractional, 1, 10);
        var loss = await sales.Create(Form(fractional, 1, 5, date, new BatchAllocationViewModel { BatchId = lossBatch.Id, Quantity = 1 }));
        check((await Summary(loss)).GrossProfit == -5 && (await Summary(loss)).GrossMarginPercentage == -100, "negative gross profit is shown accurately");

        var f1 = await Open(filtered, 100, 1000);
        await Open(other, 100, 2000);
        var mixedInvoice = await sales.Create(new CreateSaleViewModel
        {
            CustomerId = reportCustomer.Id, Date = date, Notes = "COGS filtered report",
            Lines = [new() { ItemId = filtered.Id, Quantity = 2, UnitPrice = 25 }, new() { ItemId = other.Id, Quantity = 2, UnitPrice = 50 }]
        });
        var filteredReport = await reports.Get("Sale", date, date, 1, itemId: filtered.Id, partyId: reportCustomer.Id);
        check(filteredReport.Rows.Count == 1 && filteredReport.SalesSummary!.Revenue == 50 && filteredReport.SalesSummary.CostOfGoodsSold == 20
            && filteredReport.SalesSummary.GrossProfit == 30, "item report filters actual lines rather than entire mixed invoice and separates same names");
        var filteredNumber = (await documents.Details(mixedInvoice, DocumentKind.Sale))!.Number;
        check((await reports.Get("Sale", date, date, 1, q: filteredNumber, itemId: filtered.Id)).SalesSummary!.CostOfGoodsSold == 20
            && (await reports.Get("Sale", date, date, 1, itemId: filtered.Id, partyId: customer.Id)).Rows.Count == 0,
            "sale report applies query date item and customer consistently");
        for (var n = 0; n < 51; n++)
            await sales.Create(new CreateSaleViewModel { CustomerId = reportCustomer.Id, Date = date.AddDays(1), Lines = [new() { ItemId = filtered.Id, Quantity = 1, UnitPrice = 25 }] });
        var firstPage = await reports.Get("Sale", date, date.AddDays(1), 1, itemId: filtered.Id);
        var secondPage = await reports.Get("Sale", date, date.AddDays(1), 2, itemId: filtered.Id);
        check(firstPage.Rows.Count == 50 && secondPage.Rows.Count == 2
            && firstPage.SalesSummary!.Revenue == 1325 && firstPage.SalesSummary.CostOfGoodsSold == 530
            && secondPage.SalesSummary!.Revenue == 1325 && secondPage.SalesSummary.CostOfGoodsSold == 530
            && !firstPage.Rows.Select(x => x[0]).Intersect(secondPage.Rows.Select(x => x[0])).Any(),
            "sale report paging is stable and summaries cover all filtered rows");

        var failForm = Form(filtered, 1, 25, date.AddDays(2)); failForm.Paid = 26;
        var beforeFailure = await Snapshot(db);
        await reject(() => sales.Create(failForm), "overpaid sale rejects after document stock and ledger save");
        check(await Snapshot(db) == beforeFailure, "failed paid sale rolls back COGS unit snapshots inventory ledger and request registry");
        failForm.Paid = 0;
        check(await sales.Create(failForm) > 0, "rolled-back sale key can post corrected payload");

        var raceBatch = await Open(racing, 100, 1100);
        async Task<int?> CompetingSale(CreateSaleViewModel input)
        {
            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            try { return await scope.ServiceProvider.GetRequiredService<SalesService>().Create(input); }
            catch (BusinessException) { return null; }
        }
        var competing = await Task.WhenAll(CompetingSale(Form(racing, 75, 20, date)), CompetingSale(Form(racing, 75, 20, date)));
        check(competing.Count(x => x.HasValue) == 1, "concurrent FIFO sales cannot oversell stock");
        db.ChangeTracker.Clear();
        check(await db.Batches.Where(x => x.Id == raceBatch.Id).Select(x => x.AvailableKg).SingleAsync() == 25
            && await db.Batches.Where(x => x.Id == raceBatch.Id).Select(x => x.RemainingCost).SingleAsync() == 275
            && (await Summary(competing.Single(x => x.HasValue)!.Value)).CostOfGoodsSold == 825,
            "concurrent sale preserves exact remaining stock value and winning COGS");
        var replayForm = Form(racing, 10, 20, date);
        var replayRace = await Task.WhenAll(CompetingSale(replayForm), CompetingSale(replayForm));
        check(replayRace[0] == replayRace[1] && replayRace[0].HasValue && (await Allocations(replayRace[0]!.Value)).Sum(x => x.Cost) == 110,
            "concurrent same-key sale posts one COGS snapshot");

        var dependency = await Open(manual, 100, 1000);
        var dependencySale = await sales.Create(Form(manual, 40, 15, date, new BatchAllocationViewModel { BatchId = dependency.Id, Quantity = 40 }));
        var dependencyProduction = await services.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel
        {
            Date = date.AddDays(1), ProductionStageId = stage.Id,
            Inputs = [new() { BatchId = dependency.Id, Quantity = 60 }], Lines = [new() { ItemId = produced.Id, Quantity = 60 }]
        });
        var dependentOutput = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == dependencyProduction);
        var retainedAllocations = await SnapshotAllocations(db, new[] { dependencySale });
        await cancel.Cancel(dependencySale, "Restore only sale portion");
        db.ChangeTracker.Clear();
        check(await db.Batches.Where(x => x.Id == dependency.Id).Select(x => x.AvailableKg).SingleAsync() == 40
            && await db.Batches.Where(x => x.Id == dependency.Id).Select(x => x.RemainingCost).SingleAsync() == 400
            && await db.Batches.Where(x => x.Id == dependentOutput.Id).Select(x => x.RemainingCost).SingleAsync() == 600,
            "sale cancellation restores its portion without altering later production on remaining stock");
        check(await SnapshotAllocations(db, new[] { dependencySale }) == retainedAllocations,
            "sale cancellation retains original allocation cost and unit-cost evidence");
        await reject(() => cancel.Cancel(dependencySale, "Again"), "cancelled sale cannot reverse cost twice");
        var cancelledReport = await reports.Get("Sale", date, date, 1, q: (await documents.Details(dependencySale, DocumentKind.Sale))!.Number);
        check(cancelledReport.Rows.Count == 0 && cancelledReport.SalesSummary!.CostOfGoodsSold == 0, "cancelled sale excluded from current active COGS report");
        var downstreamSale = await sales.Create(Form(produced, 1, 20, date.AddDays(2), new BatchAllocationViewModel { BatchId = dependentOutput.Id, Quantity = 1 }));
        var beforeDependencyFailure = await Snapshot(db);
        await reject(() => cancel.Cancel(dependencyProduction, "Has sale"), "sale on production output blocks production reversal");
        check(await Snapshot(db) == beforeDependencyFailure && (await Summary(downstreamSale)).CostOfGoodsSold == 10,
            "dependency rejection leaves downstream sale COGS and stock intact");

        // A narrow output can have a cost per KG beyond decimal(18,6)'s integer range.
        var highA = await Open(fractional, .001m, 999999999);
        var highB = await Open(fractional, .001m, 999999999);
        var highProduction = await services.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = stage.Id, WasteKg = .001m, WasteReason = "High-unit-cost precision fixture",
            Inputs = [new() { BatchId = highA.Id, Quantity = .001m }, new() { BatchId = highB.Id, Quantity = .001m }],
            Lines = [new() { ItemId = produced.Id, Quantity = .001m }]
        });
        var highOutput = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == highProduction);
        var highSale = await sales.Create(Form(produced, .001m, 1, date, new BatchAllocationViewModel { BatchId = highOutput.Id, Quantity = .001m }));
        check((await Allocations(highSale)).Single().UnitCost == 1999999998000m && (await Summary(highSale)).CostOfGoodsSold == 1999999998m,
            "unit-cost snapshot supports high unit values without truncation or overflow");
    }

    private static async Task<string> SnapshotAllocations(ApplicationDbContext db, int[] ids) => JsonSerializer.Serialize(
        await db.Set<SalesBatchAllocation>().AsNoTracking().Where(x => ids.Contains(x.DocumentLine.DocumentId)).OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.DocumentLineId, x.BatchId, x.Quantity, x.Cost, x.UnitCost }).ToListAsync());

    private static async Task<string> Snapshot(ApplicationDbContext db) => JsonSerializer.Serialize(new
    {
        Batches = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost }).ToListAsync(),
        Allocations = await db.Set<SalesBatchAllocation>().AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.BatchId, x.Quantity, x.Cost, x.UnitCost }).ToListAsync(),
        Documents = await db.Documents.CountAsync(), Lines = await db.Set<MaterialDocumentLine>().CountAsync(),
        Movements = await db.Set<InventoryTransaction>().CountAsync(), Requests = await db.Set<FinancialRequest>().CountAsync(),
        Ledger = await db.Set<LedgerEntry>().AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.Amount }).ToListAsync(),
        Payments = await db.Set<PartyPayment>().CountAsync(), Origins = await db.Set<BatchOrigin>().CountAsync(), Lineage = await db.Set<BatchLineage>().CountAsync()
    });
}
