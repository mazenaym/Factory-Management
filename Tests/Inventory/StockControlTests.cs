using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Inventory;

// TASK-053: stock counts, manual adjustments, reorder thresholds and their GL effect.
public static class StockControlTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        await Isolated(provider, connection, "StockControl", (db, sp) => Operational(db, sp, (ok, name) => check(ok, "Stock control: " + name), (a, name) => reject(a, "Stock control: " + name)));
        await Isolated(provider, connection, "StockControlMigration", (db, sp) => Migration(db, (ok, name) => check(ok, "Stock control migration: " + name)), migrate: false);
        await Isolated(provider, connection, "StockControlGl", (db, sp) => Ledger(db, sp, (ok, name) => check(ok, "Stock control GL: " + name), (a, name) => reject(a, "Stock control GL: " + name)));
    }

    private const string Previous = "20261208185649_FiscalPeriodsAndFinancialStatements";

    private static async Task Isolated(IServiceProvider provider, string connection, string name, Func<ApplicationDbContext, IServiceProvider, Task> run, bool migrate = true)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connection) { InitialCatalog = $"PlasticFactory_{name}_Test_" + Guid.NewGuid().ToString("N") };
        db.Database.SetConnectionString(cs.ConnectionString);
        try
        {
            if (migrate) await db.Database.MigrateAsync();
            await run(db, sp);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    // Cached AvailableKg / RemainingCost must equal the immutable movement ledger for every batch.
    private static async Task Reconciled(ApplicationDbContext db, Action<bool, string> check, string stage)
    {
        db.ChangeTracker.Clear();
        var bad = await db.Batches.AsNoTracking()
            .Select(b => new { b.Number, b.AvailableKg, b.RemainingCost, b.OriginalKg, Kg = db.Set<InventoryTransaction>().Where(t => t.BatchId == b.Id).Sum(t => t.Quantity), Cost = db.Set<InventoryTransaction>().Where(t => t.BatchId == b.Id).Sum(t => t.Cost) })
            .Where(x => x.AvailableKg != x.Kg || x.RemainingCost != x.Cost || x.AvailableKg < 0 || x.RemainingCost < 0 || x.AvailableKg > x.OriginalKg).Select(x => x.Number).ToListAsync();
        check(bad.Count == 0, $"cached batch balances reconcile with the movement ledger ({stage}) {string.Join(",", bad)}");
    }

    private static async Task Operational(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 1);
        var supplier = new Party { Name = "SC Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "SC Customer", Kind = PartyKind.Customer };
        var mixed = new Item { Code = "SC-M", Name = "SC mixed", Stage = MaterialStage.Mixed, Category = "خام" };
        var crushed = new Item { Code = "SC-C", Name = "SC crushed", Stage = MaterialStage.Crushed, Category = "مجروش" };
        var odd = new Item { Code = "SC-O", Name = "SC odd cost", Stage = MaterialStage.Other };
        db.AddRange(supplier, customer, mixed, crushed, odd);
        await db.SaveChangesAsync();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var sales = sp.GetRequiredService<SalesService>();
        var counts = sp.GetRequiredService<StockCountService>();
        var adjustments = sp.GetRequiredService<InventoryAdjustmentService>();
        var alerts = sp.GetRequiredService<StockAlertService>();
        async Task<InventoryBatch> Buy(Item item, decimal kg, decimal price, DateOnly when)
        {
            var id = await purchases.Create(new() { Date = when, SupplierId = supplier.Id, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price }] });
            return await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == id);
        }
        Task<InventoryBatch> Batch(int id) { db.ChangeTracker.Clear(); return db.Batches.AsNoTracking().SingleAsync(x => x.Id == id); }
        Task Sell(InventoryBatch b, decimal kg, DateOnly when) => sales.Create(new CreateSaleViewModel
        { CustomerId = customer.Id, Date = when, Lines = [new() { ItemId = b.ItemId, Quantity = kg, UnitPrice = 20, Allocations = [new() { BatchId = b.Id, Quantity = kg }] }] });
        async Task<List<StockCountLine>> Lines(int countId) { db.ChangeTracker.Clear(); return await db.Set<StockCountLine>().AsNoTracking().Where(x => x.StockCountId == countId).OrderBy(x => x.Id).ToListAsync(); }

        var a = await Buy(mixed, 1000, 7, date);       // 7000
        var b = await Buy(mixed, 500, 3, date);        // 1500
        var c = await Buy(crushed, 300, 10, date);     // 3000
        await Sell(c, 100, date);                      // C: 200 kg / 2000

        // ------------------------------------------------ count with gain, loss and zero differences
        var createForm = new CreateStockCountViewModel { Date = date.AddDays(1), Notes = "جرد أكتوبر" };
        var countId = await counts.Create(createForm);
        check(await counts.Create(createForm) == countId, "count creation replay returns the same draft");
        var count = await db.Set<StockCount>().AsNoTracking().SingleAsync(x => x.Id == countId);
        var lines = await Lines(countId);
        check(count.Number.StartsWith("CNT-") && count.Status == StockCountStatus.Draft && lines.Count == 3, "count snapshots every batch with stock");
        var la = lines.Single(x => x.BatchId == a.Id); var lb = lines.Single(x => x.BatchId == b.Id); var lc = lines.Single(x => x.BatchId == c.Id);
        check(la.SystemKg == 1000 && la.SnapshotUnitCost == 7 && lc.SystemKg == 200 && lc.SnapshotUnitCost == 10 && la.CountedKg == null && la.DifferenceKg == null,
            "snapshot keeps system KG and batch unit cost; counted KG empty until entered");
        var scoped = await counts.Create(new CreateStockCountViewModel { Date = date.AddDays(1), ItemId = crushed.Id });
        check((await Lines(scoped)).Select(x => x.BatchId).SequenceEqual([c.Id]), "count can be filtered by item");
        var byStage = await counts.Create(new CreateStockCountViewModel { Date = date.AddDays(1), Stage = MaterialStage.Mixed });
        check((await Lines(byStage)).Select(x => x.BatchId).OrderBy(x => x).SequenceEqual(new[] { a.Id, b.Id }.OrderBy(x => x)), "count can be filtered by stage");
        await reject(() => counts.Create(new CreateStockCountViewModel { Date = date.AddDays(1), ItemId = odd.Id }), "count without stock in scope rejected");

        await counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = la.Id, CountedKg = 990 }] });
        await reject(() => counts.Post(new PostStockCountViewModel { Id = countId }), "posting with uncounted lines rejected");
        await counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = lb.Id, CountedKg = 500 }, new() { LineId = lc.Id, CountedKg = 205, Reason = "ميزان قديم" }] });
        check((await Lines(countId)).Single(x => x.Id == la.Id).DifferenceKg == -10, "difference is computed by the database");
        await reject(() => counts.Post(new PostStockCountViewModel { Id = countId }), "difference without reason rejected");
        await reject(() => counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = la.Id, CountedKg = -1 }] }), "negative counted KG rejected");
        await reject(() => counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = la.Id, CountedKg = 1.0001m }] }), "more than three KG decimals rejected");
        var foreignLine = (await Lines(scoped))[0].Id;
        await reject(() => counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = foreignLine, CountedKg = 1 }] }), "line of another count rejected");
        await counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = la.Id, CountedKg = 990, Reason = "رطوبة" }] });
        var movementsBefore = await db.Set<InventoryTransaction>().CountAsync();
        var post = new PostStockCountViewModel { Id = countId };
        check(await counts.Post(post) == countId, "count posts");
        count = await db.Set<StockCount>().AsNoTracking().Include(x => x.Document).SingleAsync(x => x.Id == countId);
        check(count.Status == StockCountStatus.Posted && count.Document!.Kind == DocumentKind.StockCount && count.Document.Number == count.Number && count.Document.Status == DocumentStatus.Finalized,
            "posted count owns a finalized stock-count document with the same number");
        var moves = await db.Set<InventoryTransaction>().AsNoTracking().Where(x => x.DocumentId == count.DocumentId).ToListAsync();
        check(moves.Count == 2 && await db.Set<InventoryTransaction>().CountAsync() == movementsBefore + 2, "only non-zero differences create movements");
        check(moves.Single(x => x.BatchId == a.Id) is { Quantity: -10, Cost: -70 } && moves.Single(x => x.BatchId == c.Id) is { Quantity: 5, Cost: 50 },
            "loss consumed at proportional cost; gain added at current unit cost");
        var ba = await Batch(a.Id); var bb = await Batch(b.Id); var bc = await Batch(c.Id);
        check(ba.AvailableKg == 990 && ba.RemainingCost == 6930 && bb.AvailableKg == 500 && bb.RemainingCost == 1500 && bc.AvailableKg == 205 && bc.RemainingCost == 2050,
            "batch balances after count: loss, zero and gain");
        lines = await Lines(countId);
        check(lines.Single(x => x.Id == la.Id).PostedCost == -70 && lines.Single(x => x.Id == lc.Id).PostedCost == 50 && lines.Single(x => x.Id == lb.Id).PostedCost == 0, "posted cost saved per line");
        check(await counts.Post(post) == countId && await db.Set<InventoryTransaction>().CountAsync() == movementsBefore + 2, "count posting replay is idempotent");
        await reject(() => counts.Post(new PostStockCountViewModel { RequestKey = post.RequestKey, Id = scoped }), "posting key reused for another count rejected");
        await reject(() => counts.Post(new PostStockCountViewModel { Id = countId }), "count cannot be posted twice");
        await reject(() => counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = la.Id, CountedKg = 1 }] }), "posted count is read-only");
        await Reconciled(db, check, "after count posting");

        // ------------------------------------------------ recount required after a movement (movement ledger, not balances)
        var recountId = await counts.Create(new CreateStockCountViewModel { Date = date.AddDays(3), Stage = MaterialStage.Mixed });
        var rl = await Lines(recountId);
        await counts.Save(new SaveStockCountViewModel { Id = recountId, Lines = rl.Select(x => new StockCountLineInput { LineId = x.Id, CountedKg = x.SystemKg }).ToList() });
        // Same KG back on B: the cached balance equals the snapshot again, but the ledger shows movement.
        await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(3), BatchId = b.Id, Kg = -5, Reason = AdjustmentReason.Damage, ReasonText = "كيس ممزق" });
        await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(3), BatchId = b.Id, Kg = 5, Reason = AdjustmentReason.Found, ReasonText = "عُثر عليه" });
        check((await Batch(b.Id)).AvailableKg == rl.Single(x => x.BatchId == b.Id).SystemKg, "balance returned to the snapshot value");
        check((await counts.StaleLineIds(recountId)).SequenceEqual([rl.Single(x => x.BatchId == b.Id).Id]), "stale line detected from the movement ledger even with an unchanged balance");
        await Sell(a, 40, date.AddDays(3));
        await reject(() => counts.Post(new PostStockCountViewModel { Id = recountId }), "posting rejected when a counted batch moved after the snapshot");
        check((await db.Set<StockCount>().AsNoTracking().SingleAsync(x => x.Id == recountId)).Status == StockCountStatus.Draft && (await Batch(a.Id)).AvailableKg == 950,
            "rejected posting changes nothing");
        check(await counts.Recount(recountId, null) == 2, "recount refreshes only the stale lines");
        rl = await Lines(recountId);
        check(rl.Single(x => x.BatchId == a.Id) is { SystemKg: 950, CountedKg: null } && rl.Single(x => x.BatchId == b.Id).CountedKg == null, "recount takes a new snapshot and clears the old count");
        await counts.Save(new SaveStockCountViewModel { Id = recountId, Lines = rl.Select(x => new StockCountLineInput { LineId = x.Id, CountedKg = x.SystemKg }).ToList() });
        await counts.Post(new PostStockCountViewModel { Id = recountId });
        var recount = await db.Set<StockCount>().AsNoTracking().SingleAsync(x => x.Id == recountId);
        check(recount.Status == StockCountStatus.Posted && !await db.Set<InventoryTransaction>().AnyAsync(x => x.DocumentId == recount.DocumentId), "all-zero count posts without movements");

        // ------------------------------------------------ cost handling on partial and final consumption
        var o = await Buy(odd, 3, 3.33m, date);       // 9.99 total
        var first = await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = o.Id, Kg = -1, Reason = AdjustmentReason.Evaporation, ReasonText = "تبخر" });
        var adj = await db.Set<InventoryAdjustment>().AsNoTracking().SingleAsync(x => x.Id == first);
        check(adj.Number.StartsWith("ADJ-") && adj.Cost == -3.33m && (await Batch(o.Id)).RemainingCost == 6.66m, "partial loss consumes proportional cost");
        var o2 = await Buy(odd, 3, 1, date);           // 3 kg / 3.00
        await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = o2.Id, Kg = -1, Reason = AdjustmentReason.Theft, ReasonText = "سرقة" });
        check((await db.Set<InventoryAdjustment>().AsNoTracking().OrderBy(x => x.Id).LastAsync()).Cost == -1 && (await Batch(o2.Id)).RemainingCost == 2, "loss at round unit cost");
        var thirds = await Buy(odd, 3, 0, date);
        db.ChangeTracker.Clear();
        var t = await db.Batches.SingleAsync(x => x.Id == thirds.Id); t.OriginalCost = 10; t.RemainingCost = 10;
        var tm = await db.Set<InventoryTransaction>().SingleAsync(x => x.BatchId == thirds.Id); tm.Cost = 10;
        await db.SaveChangesAsync();  // a 3 kg batch costing 10.000000 (unit 3.333…)
        await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = thirds.Id, Kg = -1, Reason = AdjustmentReason.Loss, ReasonText = "فقد" });
        check((await Batch(thirds.Id)).RemainingCost == 6.666667m, "partial consumption rounds the cost toward zero at six places");
        await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = thirds.Id, Kg = -2, Reason = AdjustmentReason.Loss, ReasonText = "فقد" });
        var tb = await Batch(thirds.Id);
        check(tb.AvailableKg == 0 && tb.RemainingCost == 0, "final consumption takes the residual cost");
        var gainOnEmpty = await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = thirds.Id, Kg = 0.5m, Reason = AdjustmentReason.Found, ReasonText = "عُثر عليه" });
        check((await db.Set<InventoryAdjustment>().AsNoTracking().SingleAsync(x => x.Id == gainOnEmpty)).Cost == 1.666666m, "gain on an empty batch uses its original unit cost");

        // ------------------------------------------------ no negative stock and validation
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = b.Id, Kg = -501, Reason = AdjustmentReason.Loss, ReasonText = "x" }), "loss above available stock rejected");
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = b.Id, Kg = 1, Reason = AdjustmentReason.Found, ReasonText = "x" }), "gain above the batch original KG rejected");
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = b.Id, Kg = 1, Reason = AdjustmentReason.Theft, ReasonText = "x" }), "loss reason with positive KG rejected");
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = b.Id, Kg = -1, Reason = AdjustmentReason.Found, ReasonText = "x" }), "found reason with negative KG rejected");
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = b.Id, Kg = -1, Reason = AdjustmentReason.Other, ReasonText = " " }), "free-text reason mandatory");
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = date.AddDays(4), BatchId = b.Id, Kg = 0, Reason = AdjustmentReason.Other, ReasonText = "x" }), "zero adjustment rejected");
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = BusinessClock.Today.AddDays(1), BatchId = b.Id, Kg = -1, Reason = AdjustmentReason.Other, ReasonText = "x" }), "future adjustment rejected");
        check((await Batch(b.Id)).AvailableKg == 500, "rejected adjustments change nothing");

        // ------------------------------------------------ adjustment replay idempotency
        var form = new CreateInventoryAdjustmentViewModel { Date = date.AddDays(5), BatchId = b.Id, Kg = -2.5m, Reason = AdjustmentReason.MeasurementError, ReasonText = "فرق ميزان" };
        var adjId = await adjustments.Create(form);
        var afterFirst = await db.Set<InventoryTransaction>().CountAsync();
        form.Kg = -2.500m;
        check(await adjustments.Create(form) == adjId && await db.Set<InventoryTransaction>().CountAsync() == afterFirst && (await Batch(b.Id)).AvailableKg == 497.5m, "adjustment replay returns the original without new movement");
        form.Kg = -3;
        await reject(() => adjustments.Create(form), "adjustment key reused with a different payload rejected");

        // ------------------------------------------------ cancellation rules
        await adjustments.Cancel(adjId, "إدخال خاطئ");
        var cancelled = await db.Set<InventoryAdjustment>().AsNoTracking().Include(x => x.Document).SingleAsync(x => x.Id == adjId);
        check(cancelled.Status == DocumentStatus.Cancelled && cancelled.Document.Status == DocumentStatus.Cancelled && (await Batch(b.Id)).AvailableKg == 500 && (await Batch(b.Id)).RemainingCost == 1500
            && await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == cancelled.DocumentId) == 2, "adjustment cancellation reverses explicitly and keeps the original movement");
        await reject(() => adjustments.Cancel(adjId, "مرة ثانية"), "adjustment cannot be cancelled twice");
        await reject(() => adjustments.Cancel(first, ""), "cancellation reason required");

        // The first count touched A and C; A has moved since (sale) -> cannot cancel.
        await reject(() => counts.Cancel(countId, "خطأ"), "count cancellation rejected after a later movement on an affected batch");
        var lastCount = await counts.Create(new CreateStockCountViewModel { Date = date.AddDays(6), ItemId = crushed.Id });
        var ll = await Lines(lastCount);
        await counts.Save(new SaveStockCountViewModel { Id = lastCount, Lines = [new() { LineId = ll[0].Id, CountedKg = 200, Reason = "عجز" }] });
        await counts.Post(new PostStockCountViewModel { Id = lastCount });
        check((await Batch(c.Id)) is { AvailableKg: 200, RemainingCost: 2000 }, "second count loss on C");
        await reject(() => counts.Cancel(lastCount + 1000, "x"), "unknown count rejected");
        await reject(() => counts.Cancel(recountId, ""), "count cancellation needs a reason");
        await counts.Cancel(lastCount, "عد خاطئ");
        var lc2 = await db.Set<StockCount>().AsNoTracking().Include(x => x.Document).SingleAsync(x => x.Id == lastCount);
        check(lc2.Status == StockCountStatus.Cancelled && lc2.Document!.Status == DocumentStatus.Cancelled && (await Batch(c.Id)) is { AvailableKg: 205, RemainingCost: 2050 }
            && await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == lc2.DocumentId && x.IsReversal) == 1
            && await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == lc2.DocumentId && !x.IsReversal) == 1, "count cancellation restores balances with reversing movements; original retained");
        await reject(() => counts.Cancel(lastCount, "مرة ثانية"), "count cannot be cancelled twice");
        await reject(() => counts.Cancel(byStage, "مسودة"), "draft count cannot be cancelled");
        await Reconciled(db, check, "after adjustments and cancellations");

        // ------------------------------------------------ reports
        var shrink = await adjustments.Shrinkage(date, date.AddDays(10), null, 1);
        check(shrink.Totals.Single(x => x.Label == Labels.Stock(AdjustmentReason.Evaporation)).Value == -3.33m && shrink.Rows.All(x => x.Status == DocumentStatus.Finalized)
            && shrink.Totals.Any(x => x.Label == "فروق الجرد المرحّلة"), "shrinkage report groups finalized adjustments by reason and includes count differences");
        var variance = await counts.Variance(date, date.AddDays(10), null, 1);
        check(variance.LossKg == 10 && variance.GainKg == 5 && variance.LossValue == 70 && variance.GainValue == 50 && variance.Rows.Count == 2, "variance report lists posted count differences with value");

        // ------------------------------------------------ minimum stock and reorder alerts
        StockAlertService.ValidateThresholds(null, null);
        StockAlertService.ValidateThresholds(100, 100);
        await reject(() => Task.Run(() => StockAlertService.ValidateThresholds(200, 100)), "minimum above reorder rejected");
        await reject(() => Task.Run(() => StockAlertService.ValidateThresholds(null, 100)), "reorder without minimum rejected");
        await reject(() => Task.Run(() => StockAlertService.ValidateThresholds(1.0001m, null)), "threshold with more than three decimals rejected");
        await reject(() => sp.GetRequiredService<ItemService>().Save(new EditItemViewModel { Name = "bad", Code = "SC-BAD", Stage = MaterialStage.Other, MinStockKg = 5, ReorderKg = 4 }), "item screen validates minimum <= reorder");
        // crushed has 205 kg in stock.
        var grid = await alerts.Grid("SC-C", 1);
        var row = grid.Rows.Single();
        row.MinStockKg = 205; row.ReorderKg = 500;
        check(await alerts.SaveThresholds([row]) == 1, "thresholds saved from the bulk grid");
        row.ReorderKg = 600;
        await reject(() => alerts.SaveThresholds([row]), "stale grid row version rejected");
        var low = await alerts.LowStock(null, null, null, 1, true);
        var crushedRow = low.Rows.SingleOrDefault(x => x.ItemId == crushed.Id);
        check(crushedRow != null && crushedRow.SuggestedKg == 295 && crushedRow.LastPrice == 10 && crushedRow.LastSupplier == supplier.Name && crushedRow.LastPurchaseDate == date,
            "stock exactly at minimum is low; suggestion = reorder - current; last purchase price and supplier");
        check((await alerts.LowStock(null, null, null, 1, false)).Rows.Single(x => x.ItemId == crushed.Id) is { LastPrice: null, LastSupplier: null }, "employee view carries no price or supplier");
        db.ChangeTracker.Clear();
        var ci = await db.Set<ItemStockLevel>().SingleAsync(x => x.ItemId == crushed.Id); ci.MinStockKg = 204.999m; await db.SaveChangesAsync();
        check(!(await alerts.LowStock(null, null, null, 1, true)).Rows.Any(x => x.ItemId == crushed.Id) && await alerts.LowCount() == 0, "stock above minimum is not low");
        db.Add(new ItemStockLevel { ItemId = mixed.Id, MinStockKg = 2000 }); await db.SaveChangesAsync();
        var mi = await db.Items.SingleAsync(x => x.Id == mixed.Id);
        check(await alerts.LowCount() == 1 && (await alerts.LowStock(null, null, null, 1, true)).Rows.Single().CurrentKg == 1450 && (await alerts.LowStock(null, null, null, 1, true)).Rows.Single().SuggestedKg == 550,
            "alert stock is total available KG across all batches; suggestion falls back to the minimum");
        check((await alerts.LowStock(null, MaterialStage.Crushed, null, 1, true)).Rows.Count == 0 && (await alerts.LowStock("SC-M", null, "خام", 1, true)).Rows.Count == 1, "low-stock filters by stage, category and search");
        mi.IsActive = false; await db.SaveChangesAsync();
        check(await alerts.LowCount() == 0, "archived items raise no alert");
        await Reconciled(db, check, "end of operational scenario");

        // Downgrade must refuse while TASK-053 data exists.
        var refused = false;
        try { await db.GetService<IMigrator>().MigrateAsync(Previous); }
        catch (Microsoft.Data.SqlClient.SqlException) { refused = true; }
        db.ChangeTracker.Clear();
        check(refused && await db.Set<StockCount>().AnyAsync() && await db.Set<InventoryAdjustment>().AnyAsync(), "downgrade refused with counts/adjustments present; data intact");
    }

    private static async Task Ledger(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var supplier = new Party { Name = "GL SC Supplier", Kind = PartyKind.Supplier };
        var item = new Item { Code = "GLSC", Name = "GL stock", Stage = MaterialStage.Mixed };
        db.AddRange(supplier, item);
        await db.SaveChangesAsync();
        var before = BusinessClock.Today.AddDays(-12);
        var activation = BusinessClock.Today.AddDays(-10);
        var day = BusinessClock.Today.AddDays(-5);
        var purchases = sp.GetRequiredService<PurchaseService>();
        var adjustments = sp.GetRequiredService<InventoryAdjustmentService>();
        var counts = sp.GetRequiredService<StockCountService>();
        var accounting = sp.GetRequiredService<AccountingService>();
        var journal = sp.GetRequiredService<JournalPostingService>();
        var p = await purchases.Create(new() { Date = before, SupplierId = supplier.Id, Lines = [new() { ItemId = item.Id, Quantity = 1000, UnitPrice = 4 }] });
        var batch = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == p);
        // Pre-activation loss is part of the opening balance (no journal entry).
        await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = before, BatchId = batch.Id, Kg = -10, Reason = AdjustmentReason.Loss, ReasonText = "قبل التفعيل" });
        check(!await db.Set<JournalEntry>().AnyAsync(), "no journal entry before accounting activation");
        await accounting.Activate(new ActivationViewModel { Date = activation, Confirm = true });
        await reject(() => adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = before, BatchId = batch.Id, Kg = -1, Reason = AdjustmentReason.Loss, ReasonText = "قبل" }), "back-dated adjustment before the cutover rejected");
        var s = await journal.Settings();
        async Task Reconcile(string stage)
        {
            db.ChangeTracker.Clear();
            var integrity = await accounting.Integrity();
            foreach (var c in integrity.Checks) check(c.Difference == 0, $"reconciliation ({stage}): {c.Name}");
            var gl = await db.Set<JournalLine>().Where(x => x.AccountId == s.InventoryAccountId).SumAsync(x => x.Debit - x.Credit);
            check(gl == await db.Batches.SumAsync(x => x.RemainingCost), $"GL inventory equals SUM(RemainingCost) ({stage})");
            check(integrity.UnbalancedEntries.Count == 0, $"journal balanced ({stage})");
        }
        await Reconcile("after activation");
        var lossId = await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = day, BatchId = batch.Id, Kg = -20, Reason = AdjustmentReason.Theft, ReasonText = "سرقة" });
        var loss = await db.Set<InventoryAdjustment>().AsNoTracking().SingleAsync(x => x.Id == lossId);
        var entry = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.SourceType == JournalSourceType.InventoryAdjustment && x.SourceId == loss.DocumentId);
        check(entry.Lines.Count == 2 && entry.Lines.Single(x => x.AccountId == s.InventoryLossAccountId).Debit == 80 && entry.Lines.Single(x => x.AccountId == s.InventoryAccountId).Credit == 80,
            "loss: Dr inventory adjustment loss / Cr inventory at batch cost");
        var gainId = await adjustments.Create(new CreateInventoryAdjustmentViewModel { Date = day, BatchId = batch.Id, Kg = 5, Reason = AdjustmentReason.Found, ReasonText = "زيادة" });
        var gain = await db.Set<InventoryAdjustment>().AsNoTracking().SingleAsync(x => x.Id == gainId);
        var gainEntry = await db.Set<JournalEntry>().AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.SourceType == JournalSourceType.InventoryAdjustment && x.SourceId == gain.DocumentId);
        check(gainEntry.Lines.Single(x => x.AccountId == s.InventoryAccountId).Debit == 20 && gainEntry.Lines.Single(x => x.AccountId == s.InventoryGainAccountId).Credit == 20, "gain: Dr inventory / Cr inventory gain");
        await Reconcile("after adjustments");
        var countId = await counts.Create(new CreateStockCountViewModel { Date = day });
        var line = await db.Set<StockCountLine>().AsNoTracking().SingleAsync(x => x.StockCountId == countId);
        await counts.Save(new SaveStockCountViewModel { Id = countId, Lines = [new() { LineId = line.Id, CountedKg = line.SystemKg - 7, Reason = "رطوبة" }] });
        await counts.Post(new PostStockCountViewModel { Id = countId });
        await Reconcile("after count posting");
        // The count is the latest movement on the batch: it can be cancelled; the older adjustments no longer can.
        await reject(() => adjustments.Cancel(gainId, "خطأ"), "cancelling an adjustment after a later count movement rejected");
        await counts.Cancel(countId, "عد خاطئ");
        var countDoc = (await db.Set<StockCount>().AsNoTracking().SingleAsync(x => x.Id == countId)).DocumentId;
        check(await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.InventoryAdjustment && x.SourceId == countDoc && x.Status == JournalStatus.Reversed)
            && await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == JournalSourceType.InventoryAdjustment && x.SourceId == countDoc),
            "count cancellation reverses its journal entry");
        await Reconcile("after cancellation");
    }

    // Upgrade of a populated pre-TASK-053 database, and a safe downgrade when no TASK-053 data exists.
    private static async Task Migration(ApplicationDbContext db, Action<bool, string> check)
    {
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(Previous);
        await db.Database.ExecuteSqlRawAsync("INSERT INTO [Items] ([Code],[Name],[Category],[Stage],[IsActive],[Notes],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy]) VALUES (N'MIG-1',N'قديم',N'',0,1,N'',SYSUTCDATETIME(),N'test',SYSUTCDATETIME(),N'test')");
        await migrator.MigrateAsync();
        var item = await db.Items.AsNoTracking().SingleAsync(x => x.Code == "MIG-1");
        check(item.Name == "قديم" && !await db.Set<ItemStockLevel>().AnyAsync() && !await db.Set<StockCount>().AnyAsync(), "populated database upgrades; existing items keep data with no thresholds");
        await migrator.MigrateAsync(Previous);
        check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'StockCount'").SingleAsync() == 0, "downgrade without TASK-053 data is allowed");
        await migrator.MigrateAsync();
        db.Add(new ItemStockLevel { ItemId = item.Id, MinStockKg = 10 }); await db.SaveChangesAsync();
        var refused = false;
        try { await migrator.MigrateAsync(Previous); } catch (Microsoft.Data.SqlClient.SqlException) { refused = true; }
        check(refused && (await db.Set<ItemStockLevel>().AsNoTracking().SingleAsync(x => x.ItemId == item.Id)).MinStockKg == 10, "downgrade refused once thresholds are configured");
    }
}
