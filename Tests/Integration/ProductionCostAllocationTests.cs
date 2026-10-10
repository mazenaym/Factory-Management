using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class ProductionCostAllocationTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 1);
        var mixed = new Item { Code = "COST-M", Name = "Cost mixed" };
        var raw = new Item { Code = "COST-R", Name = "Cost sorted", Stage = MaterialStage.SortedRaw };
        var crushed = new Item { Code = "COST-C", Name = "Cost crushed", Stage = MaterialStage.Crushed };
        var finished = new Item { Code = "COST-F", Name = "Cost finished", Stage = MaterialStage.Granulated };
        var waste = new Item { Code = "COST-W", Name = "Cost sellable waste", Stage = MaterialStage.SellableWaste };
        var faultOutput = new Item { Code = "COST-FAULT", Name = "Cost database failure fixture" };
        var supplier = new Party { Name = "Cost supplier", Kind = PartyKind.Supplier };
        var crusher = new ProductionStage { Name = "Cost crusher" };
        var granulator = new ProductionStage { Name = "Cost granulator" };
        var custom = new ProductionStage { Name = "Alternative configured operation" };
        db.AddRange(mixed, raw, crushed, finished, waste, faultOutput, supplier, crusher, granulator, custom);
        await db.SaveChangesAsync();
        var production = services.GetRequiredService<ProductionService>();
        var sorting = services.GetRequiredService<SortingService>();
        var opening = services.GetRequiredService<OpeningInventoryService>();
        var documents = services.GetRequiredService<DocumentReadService>();
        var cancel = services.GetRequiredService<CancellationService>();

        async Task<InventoryBatch> Batch(int documentId) => await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == documentId);
        async Task<InventoryBatch> Open(decimal kg, decimal cost, Item? item = null)
        {
            item ??= mixed;
            return await Batch(await opening.Create(new CreateOpeningInventoryViewModel
            { ItemId = item.Id, Stage = item.Stage, Quantity = kg, HistoricalCost = cost, Date = date }));
        }
        async Task<TransformationCostViewModel> Summary(int id, DocumentKind kind = DocumentKind.Production) => new()
        {
            Document = (await documents.Details(id, kind))!,
            Outputs = await documents.Batches(id)
        };
        async Task Reconcile(int id, DocumentKind kind = DocumentKind.Production)
        {
            var cost = await Summary(id, kind);
            check(cost.Difference == 0 && cost.TotalCarriedCost == cost.AllocatedOutputCost,
                "production exact input plus new cost equals original output costs " + id);
            check(cost.DocumentLineDifference == 0, "production cent-level output lines reconcile to document " + id);
            var movements = await db.Set<InventoryTransaction>().Where(x => x.DocumentId == id && !x.IsReversal).ToListAsync();
            check(-movements.Where(x => x.Quantity < 0).Sum(x => x.Cost) == cost.InputCost
                && movements.Where(x => x.Quantity > 0).Sum(x => x.Cost) == cost.AllocatedOutputCost,
                "production cost evidence matches signed stock movements " + id);
            foreach (var output in cost.Outputs)
            {
                check(await db.Set<BatchOrigin>().Where(x => x.BatchId == output.Id).SumAsync(x => x.Quantity) == output.OriginalKg
                    && await db.Set<BatchLineage>().Where(x => x.ChildBatchId == output.Id).SumAsync(x => x.OutputKgAttributed) == output.OriginalKg,
                    "production origin and immediate lineage conserve output KG " + output.Id);
            }
        }
        Task<string> Snapshot() => SnapshotDatabase(db);
        async Task<string> FinancialEffects() => JsonSerializer.Serialize(new
        {
            Ledger = await db.Set<LedgerEntry>().OrderBy(x => x.Id).Select(x => new { x.Id, x.Amount }).ToListAsync(),
            Payments = await db.Set<PartyPayment>().CountAsync(), Expenses = await db.Set<Expense>().CountAsync(),
            Corrections = await db.Set<FinancialCorrection>().CountAsync()
        });

        // Independent expected example: one September purchase and one October opening.
        var purchase = await services.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel
        {
            Date = date.AddMonths(-1), SupplierId = supplier.Id,
            Lines = [new() { ItemId = mixed.Id, Quantity = 1000, UnitPrice = 5 }]
        });
        var a = await Batch(purchase);
        var b = await Open(1000, 9000);
        var moneyBefore = await FinancialEffects();
        var sortForm = new CreateSortingViewModel
        {
            Date = date, Inputs = [new() { BatchId = a.Id, Quantity = 1000 }, new() { BatchId = b.Id, Quantity = 1000 }],
            Lines = [new() { ItemId = raw.Id, Quantity = 2000 }]
        };
        var sortedId = await sorting.Create(sortForm);
        var sorted = await Batch(sortedId);
        var consumed = await db.Set<TransformationInput>().Where(x => x.DocumentId == sortedId).OrderBy(x => x.BatchId).ToListAsync();
        check(consumed.Count == 2 && consumed.Single(x => x.BatchId == a.Id).Cost == 5000
            && consumed.Single(x => x.BatchId == b.Id).Cost == 9000 && consumed.All(x => x.Quantity == 1000)
            && sorted.OriginalCost == 14000, "two differently priced input batches retain identity and merge to 14000");
        check(await db.Set<BatchOrigin>().Where(x => x.BatchId == sorted.Id && x.SourceBatchId == a.Id).Select(x => x.Quantity).SingleAsync() == 1000
            && await db.Set<BatchOrigin>().Where(x => x.BatchId == sorted.Id && x.SourceBatchId == b.Id).Select(x => x.Quantity).SingleAsync() == 1000,
            "mixed ancestry follows input KG not expensive-batch cost weighting");
        check(await db.Set<BatchLineage>().Where(x => x.ChildBatchId == sorted.Id).AllAsync(x => x.Method == "Proportional"),
            "existing persisted proportional method retained for estimated ancestry");
        var crushForm = new CreateProductionViewModel
        {
            Date = date.AddDays(1), ProductionStageId = crusher.Id, CostPerKg = .5m,
            Inputs = [new() { BatchId = sorted.Id, Quantity = 2000 }], Lines = [new() { ItemId = crushed.Id, Quantity = 2000 }]
        };
        var crushId = await production.Create(crushForm);
        var crush = await Batch(crushId);
        check(crush.OriginalCost == 15000 && (await Summary(crushId)).NewlyAddedCost == 1000,
            "crushing adds only its new 1000 to carried 14000");
        var granForm = new CreateProductionViewModel
        {
            Date = date.AddDays(2), ProductionStageId = granulator.Id, OtherDirectCost = 1000,
            Inputs = [new() { BatchId = crush.Id, Quantity = 2000 }], Lines = [new() { ItemId = finished.Id, Quantity = 2000 }]
        };
        var granId = await production.Create(granForm);
        var final = await Batch(granId);
        check(final.OriginalCost == 16000 && (await Summary(granId)).InputCost == 15000
            && (await Summary(granId)).NewlyAddedCost == 1000, "granulation adds new 1000 once for total 16000");
        var beforeReplay = await Snapshot();
        check(await sorting.Create(sortForm) == sortedId && await production.Create(crushForm) == crushId
            && await production.Create(granForm) == granId && await Snapshot() == beforeReplay,
            "stage replay does not reconsume inputs or capitalize direct costs twice");
        check(await FinancialEffects() == moneyBefore, "production costs do not fabricate expense payments or supplier ledger entries");
        await Reconcile(sortedId, DocumentKind.Sorting); await Reconcile(crushId); await Reconcile(granId);

        var partial = await Open(1000, 9000, raw);
        var partialId = await production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, OtherDirectCost = 100,
            Inputs = [new() { BatchId = partial.Id, Quantity = 400 }], Lines = [new() { ItemId = finished.Id, Quantity = 400 }]
        });
        var remaining = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == partial.Id);
        check(remaining.AvailableKg == 600 && remaining.RemainingCost == 5400 && (await Batch(partialId)).OriginalCost == 3700,
            "400 of 1000 KG consumes 3600 and preserves 600 KG at cost 5400");
        check((await Summary(partialId)).Document.ProductionStageId == custom.Id,
            "configured alternative flow can skip crusher and granulator sequence");
        await Reconcile(partialId);

        // Sorting can add new cost too; the following stages inherit it exactly once.
        var sortInput = await Open(100, 1000);
        var costSort = await sorting.Create(new CreateSortingViewModel
        {
            Date = date, OtherDirectCost = 20, Inputs = [new() { BatchId = sortInput.Id, Quantity = 100 }],
            Lines = [new() { ItemId = raw.Id, Quantity = 100 }]
        });
        var costRaw = await Batch(costSort);
        var costCrush = await production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = crusher.Id, OtherDirectCost = 30,
            Inputs = [new() { BatchId = costRaw.Id, Quantity = 100 }], Lines = [new() { ItemId = crushed.Id, Quantity = 100 }]
        });
        var costCrushed = await Batch(costCrush);
        var costGran = await production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = granulator.Id, OtherDirectCost = 50,
            Inputs = [new() { BatchId = costCrushed.Id, Quantity = 100 }], Lines = [new() { ItemId = finished.Id, Quantity = 100 }]
        });
        check(costRaw.OriginalCost == 1020 && costCrushed.OriginalCost == 1050 && (await Batch(costGran)).OriginalCost == 1100,
            "sorting direct cost propagates through crushing and granulation without readdition");
        await Reconcile(costSort, DocumentKind.Sorting); await Reconcile(costCrush); await Reconcile(costGran);

        var wasteA = await Open(100, 500);
        var wasteB = await Open(300, 2700);
        var wasteId = await production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, OtherDirectCost = 200,
            Inputs = [new() { BatchId = wasteA.Id, Quantity = 100 }, new() { BatchId = wasteB.Id, Quantity = 300 }],
            Lines = [new() { ItemId = finished.Id, Quantity = 300 }, new() { ItemId = waste.Id, Quantity = 40 }],
            WasteKg = 60, WasteReason = "Discarded contamination"
        });
        var wasteOutputs = await db.Batches.AsNoTracking().Where(x => x.DocumentLine.DocumentId == wasteId).ToListAsync();
        check(wasteOutputs.Count == 2 && wasteOutputs.Sum(x => x.OriginalKg) == 340
            && wasteOutputs.Single(x => x.ItemId == finished.Id).OriginalCost == 3000
            && wasteOutputs.Single(x => x.ItemId == waste.Id).OriginalCost == 400,
            "unchanged weight valuation gives sellable waste 400 and good output 3000; discarded 60 KG creates no stock value");
        var wasteGoodBatchId = wasteOutputs.Single(o => o.ItemId == finished.Id).Id;
        check(await db.Set<BatchOrigin>().Where(x => x.BatchId == wasteGoodBatchId && x.SourceBatchId == wasteA.Id)
            .Select(x => x.Quantity).SingleAsync() == 75, "unequal mixed input weights persist estimated output ancestry");
        await Reconcile(wasteId);

        // Six-decimal inventory remains authoritative; cents have their own deterministic residual.
        var small = await Open(3, .01m);
        var split = await sorting.Create(new CreateSortingViewModel
        {
            Date = date, Inputs = [new() { BatchId = small.Id, Quantity = 3 }],
            Lines = [new() { ItemId = raw.Id, Quantity = 1 }, new() { ItemId = crushed.Id, Quantity = 1 }, new() { ItemId = finished.Id, Quantity = 1 }]
        });
        var splitOutputs = await db.Batches.AsNoTracking().Where(x => x.DocumentLine.DocumentId == split).OrderBy(x => x.DocumentLineId).ToListAsync();
        check(splitOutputs.Select(x => x.OriginalCost).SequenceEqual(new[] { .003333m, .003333m, .003334m }),
            "six-decimal cost residual goes to final submitted output");
        var splitSummary = await Summary(split, DocumentKind.Sorting);
        check(splitSummary.Document.Lines.OrderBy(x => x.Id).Select(x => x.Total).SequenceEqual(new[] { 0m, 0m, .01m }),
            "cent display residual prevents independent-rounding line total drift");
        await Reconcile(split, DocumentKind.Sorting);

        var repeated = await Open(7, 1);
        var repeatedIds = new List<int>();
        for (var n = 0; n < 7; n++)
        {
            var repeatedId = await production.Create(new CreateProductionViewModel
            {
                Date = date.AddDays(n), ProductionStageId = custom.Id,
                Inputs = [new() { BatchId = repeated.Id, Quantity = 1 }],
                Lines = [new() { ItemId = raw.Id, Quantity = .333m }, new() { ItemId = crushed.Id, Quantity = .667m }]
            });
            repeatedIds.Add(repeatedId);
            check((await Summary(repeatedId)).InputCost == (n == 6 ? .142858m : .142857m),
                "partial processing deterministic consumed cost including final residual " + n);
            await Reconcile(repeatedId);
        }
        check(await db.Batches.Where(x => x.Id == repeated.Id).Select(x => x.RemainingCost).SingleAsync() == 0
            && await db.Batches.Where(x => repeatedIds.Contains(x.DocumentLine.DocumentId)).SumAsync(x => x.OriginalCost) == 1,
            "repeated fractional processing cannot lose original inventory value");

        var rollbackInput = await Open(10, 50);
        var failed = new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, OtherDirectCost = 5,
            Inputs = [new() { BatchId = rollbackInput.Id, Quantity = 5 }, new() { BatchId = partial.Id, Quantity = 601 }],
            Lines = [new() { ItemId = raw.Id, Quantity = 606 }]
        };
        var beforeFailure = await Snapshot();
        await reject(() => production.Create(failed), "later insufficient input rejects after first input consumed in memory");
        check(await Snapshot() == beforeFailure, "failed operation rolls back all input balances movements lineage costs and financial effects");
        failed.Inputs[1].Quantity = 1; failed.Lines[0].Quantity = 6;
        var recovered = await production.Create(failed);
        check(await production.Create(failed) == recovered, "failed operation leaves request key reusable for corrected payload");
        await Reconcile(recovered);

        var noRoots = await Open(2, 8);
        await db.Set<BatchOrigin>().Where(x => x.BatchId == noRoots.Id).ExecuteDeleteAsync();
        var missingRootsBefore = await Snapshot();
        await reject(() => production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id,
            Inputs = [new() { BatchId = noRoots.Id, Quantity = 1 }], Lines = [new() { ItemId = raw.Id, Quantity = 1 }]
        }), "missing ancestry rejects posting instead of fabricating roots");
        check(await Snapshot() == missingRootsBefore, "missing-root failure restores quantity cost and posting state");

        // Database failure on SECOND output: first receipt and input updates have already
        // been flushed inside the transaction by InventoryService.Receive.
        var databaseInput = await Open(8, 40);
        var dbFailure = new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, OtherDirectCost = 8,
            Inputs = [new() { BatchId = databaseInput.Id, Quantity = 8 }],
            Lines = [new() { ItemId = raw.Id, Quantity = 3 }, new() { ItemId = faultOutput.Id, Quantity = 5 }]
        };
        var dbFailureBefore = await Snapshot();
        // DDL cannot bind a parameter in a CHECK expression. Construct it in SQL only
        // from the bound integer fixture ID, never from request text.
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @ddl nvarchar(max) = N'ALTER TABLE [Batches] ADD CONSTRAINT [CK_Task046_TestFault] CHECK ([ItemId] <> ' + CONVERT(nvarchar(20), {faultOutput.Id}) + N')'; EXEC sys.sp_executesql @ddl;");
        try
        {
            var failedAtDatabase = false;
            try { await production.Create(dbFailure); }
            catch (DbUpdateException) { failedAtDatabase = true; }
            check(failedAtDatabase && await Snapshot() == dbFailureBefore,
                "database failure after first output save rolls back document receipts input costs origins lineage financial effects and key");
        }
        finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE [Batches] DROP CONSTRAINT [CK_Task046_TestFault]"); }
        var afterFaultRecovery = await production.Create(dbFailure);
        check(afterFaultRecovery > 0, "database failure leaves original request key reusable");
        await Reconcile(afterFaultRecovery);

        var fullLoss = await Open(1, 10);
        var beforeInvalid = await Snapshot();
        await reject(() => production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, Inputs = [new() { BatchId = fullLoss.Id, Quantity = 1 }],
            Lines = [], WasteKg = 1, WasteReason = "Full loss without approved exceptional-loss policy"
        }), "all-discarded operation remains rejected without exceptional-loss policy");
        foreach (var rate in new[] { -.01m, .00001m, decimal.MaxValue })
            await reject(() => production.Create(new CreateProductionViewModel
            {
                Date = date, ProductionStageId = custom.Id, CostPerKg = rate,
                Inputs = [new() { BatchId = fullLoss.Id, Quantity = 1 }], Lines = [new() { ItemId = raw.Id, Quantity = 1 }]
            }), "invalid direct-cost rate rejected safely " + rate);
        await reject(() => production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, CostPerKg = 999999999, OtherDirectCost = 1,
            Inputs = [new() { BatchId = fullLoss.Id, Quantity = 1 }], Lines = [new() { ItemId = raw.Id, Quantity = 1 }]
        }), "new direct-cost total outside money range rejected before inventory changes");
        check(await Snapshot() == beforeInvalid, "invalid cost and unsupported loss have no posting effects");

        var racing = await Open(100, 500);
        async Task<int?> Compete(bool sort)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            sp.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            try
            {
                if (sort)
                    return await sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel
                    {
                        Date = date, OtherDirectCost = 7, Inputs = [new() { BatchId = racing.Id, Quantity = 80 }],
                        Lines = [new() { ItemId = raw.Id, Quantity = 80 }]
                    });
                return await sp.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel
                {
                    Date = date, ProductionStageId = custom.Id, OtherDirectCost = 7,
                    Inputs = [new() { BatchId = racing.Id, Quantity = 80 }], Lines = [new() { ItemId = raw.Id, Quantity = 80 }]
                });
            }
            catch (BusinessException) { return null; }
        }
        var race = await Task.WhenAll(Compete(true), Compete(false));
        check(race.Count(x => x.HasValue) == 1, "competing sorting and production cannot consume same 80 KG twice");
        var winningId = race.Single(x => x.HasValue)!.Value;
        db.ChangeTracker.Clear();
        var racedRemaining = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == racing.Id);
        check(racedRemaining.AvailableKg == 20 && racedRemaining.RemainingCost == 100
            && (await Batch(winningId)).OriginalCost == 407,
            "concurrent winner retains exact remaining cost and adds direct cost once");
        var winning = await db.Documents.AsNoTracking().SingleAsync(x => x.Id == winningId);
        await Reconcile(winning.Id, winning.Kind);

        var reversalInput = await Open(3, 10);
        var reverseId = await production.Create(new CreateProductionViewModel
        {
            Date = date, ProductionStageId = custom.Id, OtherDirectCost = 2,
            Inputs = [new() { BatchId = reversalInput.Id, Quantity = 1 }], Lines = [new() { ItemId = raw.Id, Quantity = 1 }]
        });
        var reverseOriginal = await Summary(reverseId);
        await cancel.Cancel(reverseId, "Controlled correction");
        db.ChangeTracker.Clear();
        var reversedInput = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == reversalInput.Id);
        var reversedOutput = await Batch(reverseId);
        check(reversedInput.AvailableKg == 3 && reversedInput.RemainingCost == 10 && reversedOutput.AvailableKg == 0 && reversedOutput.RemainingCost == 0,
            "transformation reversal restores exact fractional input cost and removes output value");
        check((await Summary(reverseId)).TotalCarriedCost == reverseOriginal.TotalCarriedCost
            && (await Summary(reverseId)).AllocatedOutputCost == reverseOriginal.AllocatedOutputCost,
            "reversal retains original historical cost breakdown");
        await reject(() => cancel.Cancel(reverseId, "Repeated"), "operation reversal cannot apply twice");
        await reject(() => cancel.Cancel(sortedId, "Consumed"), "operation with consumed output cannot reverse history");

        var historicBefore = await HistoricalCosts(db, new[] { sortedId, crushId, granId, costSort, costCrush, costGran, wasteId, split });
        await services.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel
        {
            Date = date.AddMonths(2), SupplierId = supplier.Id,
            Lines = [new() { ItemId = mixed.Id, Quantity = 100, UnitPrice = 99 }]
        });
        var newOperationInput = await Open(10, 100);
        await production.Create(new CreateProductionViewModel
        {
            Date = date.AddMonths(2), ProductionStageId = custom.Id, CostPerKg = 9,
            Inputs = [new() { BatchId = newOperationInput.Id, Quantity = 10 }], Lines = [new() { ItemId = finished.Id, Quantity = 10 }]
        });
        check(await HistoricalCosts(db, new[] { sortedId, crushId, granId, costSort, costCrush, costGran, wasteId, split }) == historicBefore,
            "new market prices and later operating rates do not revalue historical operations");

        // Simulate the pre-fix independently rounded cent display, not new inventory costs.
        foreach (var line in await db.Set<MaterialDocumentLine>().Where(x => x.DocumentId == split).ToListAsync())
            line.Total = 0;
        await db.SaveChangesAsync();
        var legacySummary = await Summary(split, DocumentKind.Sorting);
        check(legacySummary.DocumentLineDifference == .01m && legacySummary.Difference == 0,
            "legacy cent mismatch is exposed without altering exact stock costs");
        var legacyBefore = await HistoricalCosts(db, new[] { split });
        await production.Create(new CreateProductionViewModel
        {
            Date = date.AddMonths(3), ProductionStageId = custom.Id,
            Inputs = [new() { BatchId = final.Id, Quantity = 100 }], Lines = [new() { ItemId = finished.Id, Quantity = 100 }]
        });
        check(await HistoricalCosts(db, new[] { split }) == legacyBefore, "new postings do not rewrite pre-fix historical rounding records");
    }

    private static async Task<string> SnapshotDatabase(ApplicationDbContext db) => JsonSerializer.Serialize(new
    {
        Documents = await db.Documents.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.Total, x.DirectCost, x.Status }).ToListAsync(),
        Batches = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost, x.OriginalCost }).ToListAsync(),
        Lines = await db.Set<MaterialDocumentLine>().CountAsync(), Movements = await db.Set<InventoryTransaction>().CountAsync(),
        Inputs = await db.Set<TransformationInput>().CountAsync(), Origins = await db.Set<BatchOrigin>().CountAsync(),
        Lineage = await db.Set<BatchLineage>().CountAsync(), Requests = await db.Set<FinancialRequest>().CountAsync(),
        Ledger = await db.Set<LedgerEntry>().CountAsync(), Payments = await db.Set<PartyPayment>().CountAsync(),
        Expenses = await db.Set<Expense>().CountAsync(), Corrections = await db.Set<FinancialCorrection>().CountAsync()
    });

    private static async Task<string> HistoricalCosts(ApplicationDbContext db, int[] ids) => JsonSerializer.Serialize(new
    {
        Documents = await db.Documents.AsNoTracking().Where(x => ids.Contains(x.Id)).OrderBy(x => x.Id).Select(x => new { x.Id, x.Total, x.DirectCost, x.CostPerKg }).ToListAsync(),
        Inputs = await db.Set<TransformationInput>().AsNoTracking().Where(x => ids.Contains(x.DocumentId)).OrderBy(x => x.Id).Select(x => new { x.Id, x.BatchId, x.Quantity, x.Cost }).ToListAsync(),
        Outputs = await db.Batches.AsNoTracking().Where(x => ids.Contains(x.DocumentLine.DocumentId)).OrderBy(x => x.Id).Select(x => new { x.Id, x.OriginalKg, x.OriginalCost, x.AvailableKg, x.RemainingCost }).ToListAsync(),
        Lines = await db.Set<MaterialDocumentLine>().AsNoTracking().Where(x => ids.Contains(x.DocumentId)).OrderBy(x => x.Id).Select(x => new { x.Id, x.Total }).ToListAsync()
    });
}
