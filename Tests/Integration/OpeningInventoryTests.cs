using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Controllers;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class OpeningInventoryTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var opening = services.GetRequiredService<OpeningInventoryService>();
        var cancellations = services.GetRequiredService<CancellationService>();
        var openingDate = new DateOnly(2026, 10, 1);
        var item = new Item { Code = "OPEN-M", Name = "شكاير", Stage = MaterialStage.Mixed };
        var raw = new Item { Code = "OPEN-R", Name = "شكاير", Stage = MaterialStage.SortedRaw };
        var crushed = new Item { Code = "OPEN-C", Name = "شكاير", Stage = MaterialStage.Crushed };
        var finished = new Item { Code = "OPEN-F", Name = "شكاير", Stage = MaterialStage.Granulated };
        var inactive = new Item { Code = "OPEN-INACTIVE", Name = "Archived opening", IsActive = false };
        var stage = new ProductionStage { Name = "Opening test processing" };
        var customer = new Party { Name = "Opening test customer", Kind = PartyKind.Customer };
        db.AddRange(item, raw, crushed, finished, inactive, stage, customer);
        await db.SaveChangesAsync();

        CreateOpeningInventoryViewModel Form(int? itemId = null, MaterialStage materialStage = MaterialStage.Mixed,
            decimal kg = 2000, decimal cost = 18000) => new()
        {
            ItemId = itemId ?? item.Id, Stage = materialStage, Date = openingDate,
            Quantity = kg, HistoricalCost = cost, Notes = "Paper stock schedule / رصيد افتتاحي"
        };

        var purchases = await db.Documents.CountAsync(x => x.Kind == DocumentKind.Purchase);
        var purchaseTotal = await db.Documents.Where(x => x.Kind == DocumentKind.Purchase).SumAsync(x => x.Total);
        var ledgerCount = await db.Set<LedgerEntry>().CountAsync();
        var paymentCount = await db.Set<PartyPayment>().CountAsync();
        var expenseCount = await db.Set<Expense>().CountAsync();
        var partyCount = await db.Parties.CountAsync();
        var beforeKg = await db.Batches.SumAsync(x => x.AvailableKg);
        var beforeCost = await db.Batches.SumAsync(x => x.RemainingCost);
        var form = Form();
        var id = await opening.Create(form);
        db.ChangeTracker.Clear();
        var document = await db.Documents.Include(x => x.Lines).SingleAsync(x => x.Id == id);
        var batch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == id);
        check(document.Kind == DocumentKind.OpeningBalance && document.PartyId == null && document.Status == DocumentStatus.Finalized,
            "opening is a distinct finalized material document without supplier");
        check(batch.Number.StartsWith("OBL-") && document.Number.StartsWith("OPN-"), "opening batch and document identifiable");
        check(batch.OriginalKg == 2000 && batch.AvailableKg == 2000 && batch.OriginalCost == 18000 && batch.RemainingCost == 18000,
            "opening example preserves exact KG and historical cost");
        check(document.Lines.Single().UnitPrice == 9 && document.Lines.Single().Total == 18000,
            "opening unit cost derived from supplied historical total");
        check(await db.Batches.SumAsync(x => x.AvailableKg) == beforeKg + 2000 && await db.Batches.SumAsync(x => x.RemainingCost) == beforeCost + 18000,
            "opening increases inventory quantity and value exactly");
        var receipt = await db.Set<InventoryTransaction>().SingleAsync(x => x.DocumentId == id);
        check(receipt.BatchId == batch.Id && receipt.Quantity == 2000 && receipt.Cost == 18000 && !receipt.IsReversal,
            "opening creates exactly one stock receipt");
        check(batch.Date == openingDate && document.Date == openingDate && document.Notes == form.Notes,
            "opening preserves historical date and paper reference");
        check(await db.Set<BatchOrigin>().AnyAsync(x => x.BatchId == batch.Id && x.SourceBatchId == batch.Id && x.Quantity == 2000),
            "opening self-root persists traceability without invented purchase");
        check(await db.Documents.CountAsync(x => x.Kind == DocumentKind.Purchase) == purchases
            && await db.Documents.Where(x => x.Kind == DocumentKind.Purchase).SumAsync(x => x.Total) == purchaseTotal
            && await db.Set<LedgerEntry>().CountAsync() == ledgerCount && await db.Set<PartyPayment>().CountAsync() == paymentCount
            && await db.Set<Expense>().CountAsync() == expenseCount && await db.Parties.CountAsync() == partyCount,
            "opening creates no purchase payable payment expense or historical supplier");
        check(DocumentLinks.Details(document) == "/Inventory/OpeningDetails/" + id, "opening source links to dedicated MVC details");
        check(await opening.Create(form) == id && await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == id) == 1,
            "opening replay returns original receipt without extra stock");
        form.Quantity = 2000.000m;
        form.HistoricalCost = 18000.00m;
        check(await opening.Create(form) == id, "equivalent numeric precision retains opening replay identity");
        form.HistoricalCost = 18001;
        await reject(() => opening.Create(form), "opening changed-payload replay rejected");
        form.HistoricalCost = 18000;

        var second = await opening.Create(Form(kg: 1000, cost: 11000));
        var rawOpening = await opening.Create(Form(raw.Id, MaterialStage.SortedRaw, 100, 1200));
        var finishedOpening = await opening.Create(Form(finished.Id, MaterialStage.Granulated, 100, 1500));
        check(await db.Batches.CountAsync(x => x.ItemId == item.Id) == 2
            && await db.Batches.Where(x => x.DocumentLine.DocumentId == second).Select(x => x.OriginalCost).SingleAsync() == 11000
            && await db.Batches.Where(x => x.DocumentLine.DocumentId == rawOpening).Select(x => x.OriginalCost).SingleAsync() == 1200,
            "multiple openings retain separate costs and same-name stage items");

        foreach (var invalidKg in new[] { 0m, -1m, 0.0001m, 1000000000m })
            await reject(() => opening.Create(Form(kg: invalidKg)), "opening invalid KG rejected: " + invalidKg);
        foreach (var invalidCost in new[] { -1m, 0.001m, 1000000000m })
            await reject(() => opening.Create(Form(cost: invalidCost)), "opening invalid historical cost rejected: " + invalidCost);
        await reject(() => opening.Create(Form(raw.Id)), "opening mismatched item stage rejected");
        await reject(() => opening.Create(Form(materialStage: (MaterialStage)999)), "opening undefined stage rejected");
        await reject(() => opening.Create(Form(inactive.Id)), "opening inactive item rejected");
        await reject(() => opening.Create(Form(int.MaxValue)), "opening missing item rejected");
        var invalidDate = Form(); invalidDate.Date = default;
        await reject(() => opening.Create(invalidDate), "opening missing effective date rejected");
        var invalidKey = Form(); invalidKey.RequestKey = Guid.Empty;
        await reject(() => opening.Create(invalidKey), "opening missing replay key rejected");
        var invalidNotes = Form(); invalidNotes.Notes = new string('x', 2001);
        await reject(() => opening.Create(invalidNotes), "opening excessive reference rejected");
        check(await db.Batches.CountAsync(x => x.ItemId == item.Id) == 2, "invalid openings leave no partial stock");

        var production = services.GetRequiredService<ProductionService>();
        var sorting = await services.GetRequiredService<SortingService>().Create(new CreateSortingViewModel
        {
            Date = openingDate.AddDays(1), Inputs = [new() { BatchId = batch.Id, Quantity = 200 }],
            Lines = [new() { ItemId = raw.Id, Quantity = 200 }]
        });
        var sortedBatch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == sorting);
        var crushing = await production.Create(new CreateProductionViewModel
        {
            Date = openingDate.AddDays(2), ProductionStageId = stage.Id,
            Inputs = [new() { BatchId = sortedBatch.Id, Quantity = 200 }], Lines = [new() { ItemId = crushed.Id, Quantity = 200 }]
        });
        var crushedBatch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == crushing);
        var granulation = await production.Create(new CreateProductionViewModel
        {
            Date = openingDate.AddDays(3), ProductionStageId = stage.Id,
            Inputs = [new() { BatchId = crushedBatch.Id, Quantity = 200 }], Lines = [new() { ItemId = finished.Id, Quantity = 200 }]
        });
        var output = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == granulation);
        check(output.OriginalCost == 1800
            && await db.Set<BatchOrigin>().AnyAsync(x => x.BatchId == output.Id && x.SourceBatchId == batch.Id && x.Quantity == 200),
            "opening passes sorting crushing granulation with historical cost and root lineage");
        check(await db.Batches.Where(x => x.Id == batch.Id).Select(x => x.RemainingCost).SingleAsync() == 16200,
            "partial production leaves correct opening cost");

        var sale = await services.GetRequiredService<SalesService>().Create(new CreateSaleViewModel
        {
            CustomerId = customer.Id, Date = new DateOnly(2026, 11, 1),
            Lines = [new() { ItemId = finished.Id, Quantity = 50, UnitPrice = 20 }]
        });
        var saleCost = await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == sale).SumAsync(x => x.Cost);
        check(saleCost == 750, "FIFO sells opening finished goods at their historical cost across months");
        var sources = (await services.GetRequiredService<SalesTraceabilityService>().Sources(sale)).Values.SelectMany(x => x).ToList();
        check(sources.Single().OriginKind == DocumentKind.OpeningBalance && sources.Single().SupplierName == "" && sources.Single().SoldKg == 50,
            "sale traceability marks opening origin without supplier null failure");
        var manualSale = await services.GetRequiredService<SalesService>().Create(new CreateSaleViewModel
        {
            CustomerId = customer.Id, Date = new DateOnly(2026, 12, 1),
            Lines = [new() { ItemId = finished.Id, Quantity = 100, UnitPrice = 20, Allocations = [new() { BatchId = output.Id, Quantity = 100 }] }]
        });
        check(await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == manualSale).SumAsync(x => x.Cost) == 900,
            "manual sale consumes opening-derived historical production cost");
        check((await services.GetRequiredService<SalesTraceabilityService>().Sources(manualSale)).Values.SelectMany(x => x).Single().SourceBatchId == batch.Id,
            "sale through multiple stages retains opening root");
        await reject(() => cancellations.Cancel(id, "Consumed"), "cannot reverse opening consumed by production");
        await reject(() => cancellations.Cancel(finishedOpening, "Sold"), "cannot reverse opening consumed by sale");
        await cancellations.Cancel(sale, "Restore sale");
        await reject(() => cancellations.Cancel(finishedOpening, "Previously used"), "historical downstream reversal does not permit erasing opening");
        await reject(() => services.GetRequiredService<SalesService>().Create(new CreateSaleViewModel
        {
            CustomerId = customer.Id, Date = openingDate.AddDays(-1),
            Lines = [new() { ItemId = item.Id, Quantity = 1, UnitPrice = 10, Allocations = [new() { BatchId = batch.Id, Quantity = 1 }] }]
        }), "opening cannot be consumed before effective date");

        var correction = await opening.Create(Form(kg: 3, cost: 10));
        var correctedBatch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == correction);
        await reject(() => cancellations.Cancel(correction, ""), "opening reversal requires reason");
        await cancellations.Cancel(correction, "Paper quantity incorrect");
        db.ChangeTracker.Clear();
        var retained = await db.Documents.Include(x => x.Lines).SingleAsync(x => x.Id == correction);
        var reversed = await db.Batches.SingleAsync(x => x.Id == correctedBatch.Id);
        check(retained.Date == openingDate && retained.Total == 10 && retained.Lines.Single().Quantity == 3
            && retained.Status == DocumentStatus.Cancelled && retained.CancellationReason == "Paper quantity incorrect",
            "opening reversal preserves historical document and reason");
        check(reversed.AvailableKg == 0 && reversed.RemainingCost == 0 && reversed.OriginalCost == 10
            && await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == correction) == 2
            && await db.Set<InventoryTransaction>().AnyAsync(x => x.DocumentId == correction && x.IsReversal && x.Quantity == -3 && x.Cost == -10),
            "unused opening controlled reversal adds exact opposite movement");
        await reject(() => cancellations.Cancel(correction, "Again"), "opening reversal cannot double subtract");
        check(await opening.Create(Form(kg: 3, cost: 10)) != correction, "corrected opening is a separate posting");
        var zeroCost = await opening.Create(Form(kg: 1, cost: 0));
        check(await db.Batches.Where(x => x.DocumentLine.DocumentId == zeroCost).Select(x => x.OriginalCost).SingleAsync() == 0,
            "explicit known zero historical cost is accepted");

        // Fractional unit cost must never replace the authoritative historical total.
        var fraction = await opening.Create(Form(finished.Id, MaterialStage.Granulated, 3, 10));
        var fractionBatch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == fraction);
        for (var n = 0; n < 3; n++)
            await services.GetRequiredService<SalesService>().Create(new CreateSaleViewModel
            {
                CustomerId = customer.Id, Date = openingDate.AddMonths(n + 1),
                Lines = [new() { ItemId = finished.Id, Quantity = 1, UnitPrice = 5, Allocations = [new() { BatchId = fractionBatch.Id, Quantity = 1 }] }]
            });
        check(await db.Set<SalesBatchAllocation>().Where(x => x.BatchId == fractionBatch.Id).SumAsync(x => x.Cost) == 10
            && await db.Batches.Where(x => x.Id == fractionBatch.Id).Select(x => x.RemainingCost).SingleAsync() == 0,
            "opening partial sales consume exact historical cost including final rounding residual");

        var concurrent = Form(kg: 7, cost: 21);
        async Task<int> PostInScope()
        {
            using var scope = services.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            return await scope.ServiceProvider.GetRequiredService<OpeningInventoryService>().Create(concurrent);
        }
        var race = await Task.WhenAll(PostInScope(), PostInScope());
        check(race[0] == race[1] && await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == race[0]) == 1,
            "concurrent opening retries post exactly one receipt");

        var metrics = await services.GetRequiredService<DashboardService>().Dashboard(openingDate, openingDate.AddMonths(1).AddDays(-1));
        check(metrics["قيمة المشتريات"] == purchaseTotal, "October purchases unchanged by opening inventory");
        var prices = await services.GetRequiredService<ReportService>().Get("Prices", openingDate, openingDate.AddMonths(3), 1, itemId: item.Id);
        check(prices.Rows.Count == 0, "opening historical costs do not appear as monthly purchase prices");
        var workbench = await services.GetRequiredService<WorkbenchReadService>().Materials(batch.ItemId, null, 1);
        check(workbench.Selected!.Quantity == await db.Batches.Where(x => x.ItemId == batch.ItemId).SumAsync(x => x.AvailableKg),
            "material workbench includes opening inventory without supplier");

        foreach (var method in typeof(InventoryController).GetMethods().Where(x => x.Name is "Opening" or "OpeningDetails" or "ReverseOpening"))
            check(method.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "Finance", "opening MVC finance policy: " + method.Name);
        var controller = ActivatorUtilities.CreateInstance<InventoryController>(services);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } };
        var invalidForm = Form();
        controller.ModelState.AddModelError("Quantity", "Invalid input");
        var documentCount = await db.Documents.CountAsync();
        var invalidResult = (ViewResult)await controller.Opening(invalidForm);
        check(ReferenceEquals(invalidResult.Model, invalidForm) && await db.Documents.CountAsync() == documentCount,
            "opening invalid MVC model preserves input and does not post");
        check(await controller.OpeningDetails(int.MaxValue) is NotFoundResult
            && await controller.ReverseOpening((await db.Documents.FirstAsync(x => x.Kind == DocumentKind.Purchase)).Id, "Wrong kind") is NotFoundResult,
            "opening routes reject missing documents and purchase reversal");
        foreach (var b in await db.Batches.AsNoTracking().Where(x => x.ItemId == item.Id || x.ItemId == raw.Id || x.ItemId == crushed.Id || x.ItemId == finished.Id).ToListAsync())
            check(b.RemainingCost == await db.Set<InventoryTransaction>().Where(x => x.BatchId == b.Id).SumAsync(x => x.Cost),
                "opening cost ledger reconciles " + b.Number);
    }
}
