using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class MaterialStockTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check,
        Func<Func<Task>, string, Task> reject)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection)
        { InitialCatalog = "PlasticFactory_MaterialStock_Test_" + Guid.NewGuid().ToString("N") };
        db.Database.SetConnectionString(cs.ConnectionString);
        try
        {
            await db.Database.MigrateAsync();
            await Run(db, sp, provider, cs.ConnectionString, (ok, name) => check(ok, "Material stock: " + name),
                (action, name) => reject(action, "Material stock: " + name));
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private static async Task Run(ApplicationDbContext db, IServiceProvider sp, IServiceProvider provider, string connection,
        Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 1);
        var raw = new Item { Code = "MS-RAW", Name = "Material stock raw", Stage = MaterialStage.Mixed };
        var sorted = new Item { Code = "MS-SORT", Name = "Material stock sorted", Stage = MaterialStage.SortedRaw };
        var crushed = new Item { Code = "MS-CRUSH", Name = "Material stock crushed", Stage = MaterialStage.Crushed };
        var finished = new Item { Code = "MS-FIN", Name = "Material stock finished", Stage = MaterialStage.Granulated };
        var waste = new Item { Code = "MS-WASTE", Name = "Material stock waste", Stage = MaterialStage.SellableWaste };
        var supplier = new Party { Name = "MS Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "MS Customer", Kind = PartyKind.Customer };
        var crusher = new ProductionStage { Name = "كسارة" };
        var granulator = new ProductionStage { Name = "خرازة" };
        db.AddRange(raw, sorted, crushed, finished, waste, supplier, customer, crusher, granulator);
        await db.SaveChangesAsync();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var sorting = sp.GetRequiredService<SortingService>();
        var production = sp.GetRequiredService<ProductionService>();
        var sales = sp.GetRequiredService<SalesService>();
        var cancellations = sp.GetRequiredService<CancellationService>();
        async Task<MaterialStockViewModel> Stock(Item item, DateOnly? cutoff = null) =>
            await MaterialStockQuery.Balances(db, cutoff).SingleAsync(x => x.ItemId == item.Id);
        Task<int> Buy(Item item, decimal kg, decimal price, DateOnly when) => purchases.Create(new()
        { Date = when, SupplierId = supplier.Id, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price }] });
        CreateSaleViewModel Sale(Item item, decimal kg, DateOnly? when = null) => new()
        { CustomerId = customer.Id, Date = when ?? date.AddDays(10), Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = 30 }] };
        async Task<string> Snapshot() => JsonSerializer.Serialize(new
        {
            Docs = await db.Documents.CountAsync(), Requests = await db.Set<FinancialRequest>().CountAsync(),
            Moves = await db.Set<InventoryTransaction>().CountAsync(), Ledger = await db.Set<LedgerEntry>().CountAsync(),
            Inputs = await db.Set<TransformationInput>().CountAsync(), Origins = await db.Set<BatchOrigin>().CountAsync(),
            Stock = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost }).ToListAsync()
        });
        async Task Rollback(Func<Task> action, string label)
        {
            var before = await Snapshot();
            await reject(action, label);
            check(await Snapshot() == before, label + " leaves all balances and records unchanged");
        }

        var a = await Buy(raw, 500, 10, date);
        var b = await Buy(raw, 300, 20, date.AddDays(1));
        check((await Stock(raw)).Quantity == 800 && (await Stock(raw)).Cost == 11000, "two receipts become one 800 KG material balance");
        check((await Stock(raw, date)).Quantity == 500, "receipt after selected date is excluded from availability");
        check((await Stock(sorted)).Quantity == 0, "a material without receipts has a zero balance");
        check(await db.Batches.CountAsync(x => x.DocumentLine.DocumentId == a || x.DocumentLine.DocumentId == b) == 2,
            "separate incoming records and historical purchase quantities are preserved");
        var form = new CreateSortingViewModel
        {
            Date = date.AddDays(2), Inputs = [new() { ItemId = raw.Id, Quantity = 650 }],
            Lines = [new() { ItemId = sorted.Id, Quantity = 600 }, new() { ItemId = waste.Id, Quantity = 30 }],
            WasteKg = 20, WasteReason = "Discarded", CostPerKg = 1, OtherDirectCost = 50
        };
        var sortId = await sorting.Create(form);
        check((await Stock(raw)).Quantity == 150 && (await Stock(raw)).Cost == 3000, "650 KG sorting crosses receipts and leaves 150 KG worth 3000");
        check((await Stock(sorted)).Quantity == 600 && (await Stock(waste)).Quantity == 30,
            "sorting adds separate good and sellable-waste material balances");
        var input = await db.Set<TransformationInput>().AsNoTracking().Where(x => x.DocumentId == sortId).OrderBy(x => x.BatchId).ToListAsync();
        check(input.Count == 2 && input[0].Quantity == 500 && input[1].Quantity == 150 && input.Sum(x => x.Cost) == 8000,
            "automatic FIFO consumption preserves actual input costs");
        check((await Stock(sorted)).Cost + (await Stock(waste)).Cost == 8700,
            "8000 material cost plus 700 new direct cost reconciles to outputs including sellable waste");
        check(await db.Set<BatchOrigin>().Where(x => x.Batch.DocumentLine.DocumentId == sortId).SumAsync(x => x.Quantity) == 630,
            "estimated sources conserve actual output weight after discarded waste");
        var after = await Snapshot();
        check(await sorting.Create(form) == sortId && await Snapshot() == after, "same material request replays without duplicate stock");
        form.CostPerKg = 2;
        await Rollback(() => sorting.Create(form), "changed request payload is rejected");
        form.CostPerKg = 1;
        await Rollback(() => sorting.Create(new() { Date = date.AddDays(3), Inputs = [new() { ItemId = raw.Id, Quantity = 151 }],
            Lines = [new() { ItemId = sorted.Id, Quantity = 151 }] }), "sorting beyond total material availability");
        await Rollback(() => sorting.Create(new() { Date = date.AddDays(3), Inputs = [new() { ItemId = raw.Id, Quantity = 20 }, new() { ItemId = raw.Id, Quantity = 10 }],
            Lines = [new() { ItemId = sorted.Id, Quantity = 30 }] }), "duplicate material input is rejected");
        await Rollback(() => sorting.Create(new() { Date = date.AddDays(3), Inputs = [new() { ItemId = raw.Id, Quantity = 10 }],
            Lines = [new() { ItemId = sorted.Id, Quantity = 9 }] }), "unbalanced mass is rejected");

        // Two production receipts of the same output must be consumable as a single material.
        async Task<int> Crush(decimal kg) => await production.Create(new()
        { Date = date.AddDays(3), ProductionStageId = crusher.Id, Inputs = [new() { ItemId = sorted.Id, Quantity = kg }],
            Lines = [new() { ItemId = crushed.Id, Quantity = kg }], CostPerKg = 1 });
        var c1 = await Crush(200); var c2 = await Crush(300);
        var granulate = await production.Create(new()
        { Date = date.AddDays(4), ProductionStageId = granulator.Id, Inputs = [new() { ItemId = crushed.Id, Quantity = 450 }],
            Lines = [new() { ItemId = finished.Id, Quantity = 450 }], CostPerKg = 2 });
        check((await Stock(sorted)).Quantity == 100 && (await Stock(crushed)).Quantity == 50 && (await Stock(finished)).Quantity == 450,
            "sorting crusher and granulator share the material quantity workflow");
        check(await db.Set<TransformationInput>().CountAsync(x => x.DocumentId == granulate) == 2,
            "granulation consumes 450 KG across both production sources without a source selection");
        var finishedCost = (await Stock(finished)).Cost;
        var sale = Sale(finished, 100);
        var saleId = await sales.Create(sale);
        var soldCost = await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == saleId).SumAsync(x => x.Cost);
        check((await Stock(finished)).Quantity == 350 && (await Stock(finished)).Cost + soldCost == finishedCost,
            "partial sale preserves unsold quantity and exact original value");
        check(await sales.Create(sale) == saleId && (await Stock(finished)).Quantity == 350, "sale retry is idempotent");
        var traced = await sp.GetRequiredService<SalesTraceabilityService>().Sources(saleId);
        check(traced.Values.SelectMany(x => x).Sum(x => x.SoldKg) == 100, "source audit remains available for automatically allocated sales");
        var profit = await sp.GetRequiredService<ReportService>().Get("Sale", date, date.AddDays(20), 1, itemId: finished.Id);
        check(profit.SalesSummary!.CostOfGoodsSold == soldCost && profit.SalesSummary.Revenue == 3000, "sales report uses preserved actual COGS");
        await Rollback(() => cancellations.Cancel(granulate, "Consumed outputs"), "cancelling consumed production remains guarded");
        await cancellations.Cancel(saleId, "Return sale");
        check((await Stock(finished)).Quantity == 450 && (await Stock(finished)).Cost == finishedCost,
            "sale cancellation restores the material quantity and historical cost exactly");
        await Rollback(() => cancellations.Cancel(saleId, "Again"), "duplicate cancellation is rejected");
        var reversible = await production.Create(new() { Date = date.AddDays(5), ProductionStageId = crusher.Id,
            Inputs = [new() { ItemId = raw.Id, Quantity = 10 }], Lines = [new() { ItemId = crushed.Id, Quantity = 10 }] });
        await cancellations.Cancel(reversible, "Unused operation");
        check((await Stock(raw)).Quantity == 150 && (await Stock(crushed)).Quantity == 50, "unused production cancellation restores both material balances");
        var reversiblePurchase = await Buy(raw, 11, 7, date.AddDays(6));
        await cancellations.Cancel(reversiblePurchase, "Unused receipt");
        check((await Stock(raw)).Quantity == 150 && (await Stock(raw)).Cost == 3000, "unused incoming cancellation preserves prior material stock");
        await Rollback(() => cancellations.Cancel(a, "Used receipt"), "used receipt cannot erase downstream cost evidence");

        await Buy(raw, 100, 99, date.AddMonths(1));
        await Rollback(() => sales.Create(Sale(raw, 151)), "future incoming cannot fund an earlier sale");
        var repeatedLines = Sale(raw, 100);
        repeatedLines.Lines.Add(new() { ItemId = raw.Id, Quantity = 60, UnitPrice = 30 });
        await Rollback(() => sales.Create(repeatedLines), "repeated sale lines cannot overspend one material balance");
        var validLines = Sale(raw, 80);
        validLines.Lines.Add(new() { ItemId = raw.Id, Quantity = 70, UnitPrice = 30 });
        var validSale = await sales.Create(validLines);
        check((await Stock(raw, date.AddDays(10))).Quantity == 0 && (await Stock(raw)).Quantity == 100,
            "multiple valid sale lines share the remaining balance and leave future stock intact");
        check(await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == validSale).SumAsync(x => x.Cost) == 3000,
            "final material depletion takes the exact residual cost");
        await cancellations.Cancel(validSale, "Restore raw for concurrency");

        var daily = await sp.GetRequiredService<WorkbenchReadService>().Daily(date, date.AddDays(10));
        check(daily.Stock.Single(x => x.ItemId == raw.Id).Quantity == 250, "dashboard uses total current material balance");
        var workbench = await sp.GetRequiredService<WorkbenchReadService>().Materials(crushed.Id, null, 1);
        check(workbench.Selected!.Quantity == 50 && workbench.SuggestedStageId == granulator.Id, "workbench suggests configured next stage for material");
        var controller = ActivatorUtilities.CreateInstance<InventoryController>(sp);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = sp } };
        var material = (MaterialInventoryViewModel)((ViewResult)await controller.Material(raw.Id)).Model!;
        check(material.Stock.Quantity == 250 && material.Movements.Any(x => x.IsReversal), "material history includes combined transactions and reversals");
        check(await controller.Material(int.MaxValue) is NotFoundResult, "unknown material is not found");
        var index = (List<MaterialStockViewModel>)((ViewResult)await controller.Index(null, "MS-RAW")).Model!;
        check(index.Count == 1 && index[0].Quantity == 250, "inventory search returns one total row per material");

        // Real competing posts use separate DbContexts and the same existing database posting lock.
        var racingItem = new Item { Code = "MS-RACE", Name = "Racing material", Stage = MaterialStage.Mixed };
        db.Add(racingItem); await db.SaveChangesAsync();
        await Buy(racingItem, 40, 10, date); await Buy(racingItem, 60, 20, date);
        async Task<bool> CompetingPost(bool process)
        {
            using var child = provider.CreateScope();
            child.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(connection);
            try
            {
                if (process) await child.ServiceProvider.GetRequiredService<SortingService>().Create(new()
                { Date = date.AddDays(10), Inputs = [new() { ItemId = racingItem.Id, Quantity = 70 }], Lines = [new() { ItemId = waste.Id, Quantity = 70 }] });
                else await child.ServiceProvider.GetRequiredService<SalesService>().Create(Sale(racingItem, 70));
                return true;
            }
            catch (BusinessException) { return false; }
        }
        var results = await Task.WhenAll(CompetingPost(false), CompetingPost(true));
        db.ChangeTracker.Clear();
        check(results.Count(x => x) == 1 && (await Stock(racingItem)).Quantity == 30,
            "concurrent sale and sorting permit one 70 KG withdrawal from a 100 KG material balance");
        var archived = await db.Items.SingleAsync(x => x.Id == racingItem.Id); archived.IsActive = false; await db.SaveChangesAsync();
        await Rollback(() => sales.Create(Sale(racingItem, 1)), "archived input cannot be sold");
        await Rollback(() => sorting.Create(new() { Date = date.AddDays(10), Inputs = [new() { ItemId = racingItem.Id, Quantity = 1 }],
            Lines = [new() { ItemId = waste.Id, Quantity = 1 }] }), "archived input cannot be processed");

        foreach (var batch in await db.Batches.AsNoTracking().ToListAsync())
        {
            check(batch.AvailableKg == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Quantity)
                && batch.RemainingCost == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Cost),
                "immutable quantity and cost ledger reconcile for " + batch.Number);
        }
        check(!db.Database.HasPendingModelChanges(), "no database migration or historical rewrite is needed");
    }
}
