using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class SalesCogsMigrationTests
{
    public static async Task Run(IServiceProvider provider, string connectionString, Action<bool, string> check)
    {
        using var scope = provider.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var cs = new SqlConnectionStringBuilder(connectionString)
        { InitialCatalog = "PlasticFactory_CogsUpgrade_" + Guid.NewGuid().ToString("N") };
        db.Database.SetConnectionString(cs.ConnectionString);
        const string previous = "20261008115208_InitialCreate";
        var migrator = db.GetService<IMigrator>();
        try
        {
            await migrator.MigrateAsync(previous);
            var item = new Item { Code = "LEGACY-COGS", Name = "Legacy finished", Stage = MaterialStage.Granulated };
            var party = new Party { Name = "Legacy customer", Kind = PartyKind.Customer };
            db.AddRange(item, party);
            await db.SaveChangesAsync();
            async Task<int> LegacySale(decimal quantity, decimal cost, bool cancelled)
            {
                var opening = await services.GetRequiredService<OpeningInventoryService>().Create(new CreateOpeningInventoryViewModel
                { ItemId = item.Id, Stage = item.Stage, Quantity = quantity, HistoricalCost = cost, Date = new(2026, 9, 1) });
                var batch = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == opening);
                return await services.GetRequiredService<PostingService>().Atomic(async () =>
                {
                    var sale = new MaterialDocument { Kind = DocumentKind.Sale, PartyId = party.Id, Date = new(2026, 10, 1),
                        Number = "LEGACY-" + opening, RequestKey = Guid.NewGuid(), Total = quantity * 15, OutputKg = quantity };
                    var line = new MaterialDocumentLine { Document = sale, ItemId = item.Id, Quantity = quantity, UnitPrice = 15, Total = sale.Total };
                    sale.Lines.Add(line);
                    db.Add(sale);
                    var consumed = services.GetRequiredService<InventoryService>().Consume(batch, quantity, sale);
                    await db.SaveChangesAsync();
                    // Simulate the previous application's schema, which has no UnitCost column.
                    await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO SaleAllocation (DocumentLineId,BatchId,Quantity,Cost,CreatedAt,CreatedBy,UpdatedAt,UpdatedBy) VALUES ({line.Id},{batch.Id},{quantity},{consumed},{new DateTime(2026, 10, 1)},N'legacy',{new DateTime(2026, 10, 1)},N'legacy')");
                    if (cancelled)
                    {
                        batch.AvailableKg += quantity;
                        batch.RemainingCost += consumed;
                        db.Add(new InventoryTransaction { Batch = batch, Document = sale, Quantity = quantity, Cost = consumed, IsReversal = true });
                        sale.Status = DocumentStatus.Cancelled;
                        sale.CancellationReason = "Legacy cancellation";
                    }
                    return sale.Id;
                });
            }
            var sold = await LegacySale(3, 10, false);
            await LegacySale(5, 0, false);
            var cancelled = await LegacySale(2, 7, true);
            async Task<string> Evidence() => (await db.Database.SqlQueryRaw<string>("SELECT (SELECT Id,DocumentLineId,BatchId,Quantity,Cost,CreatedAt,CreatedBy,UpdatedAt,UpdatedBy FROM SaleAllocation ORDER BY Id FOR JSON PATH) AS [Value]").ToListAsync()).Single();
            async Task<bool> HasColumn() => (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.columns WHERE object_id=OBJECT_ID(N'SaleAllocation') AND name=N'UnitCost'").ToListAsync()).Single() == 1;
            var before = await Evidence();
            var balances = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost }).ToListAsync();
            await migrator.MigrateAsync();
            var allocations = await db.Set<SalesBatchAllocation>().AsNoTracking().OrderBy(x => x.Id).ToListAsync();
            check(allocations.Select(x => x.UnitCost).SequenceEqual(new[] { 3.333333m, 0m, 3.5m }), "COGS migration backfills depleted zero-cost and cancelled allocations from historical evidence");
            check(await Evidence() == before && balances.SequenceEqual(await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost }).ToListAsync()),
                "COGS migration preserves allocation IDs quantities costs audit fields and stock balances");
            check(await db.Documents.Where(x => x.Id == cancelled).Select(x => x.Status).SingleAsync() == DocumentStatus.Cancelled,
                "COGS migration preserves cancelled historical sale status");
            await migrator.MigrateAsync(previous);
            check(!await HasColumn() && await Evidence() == before, "COGS migration downgrade removes only unit-cost snapshot");
            var badLine = await db.Set<MaterialDocumentLine>().Where(x => x.DocumentId == sold).Select(x => x.Id).SingleAsync();
            async Task RejectUpgrade(string name)
            {
                try { await migrator.MigrateAsync(); }
                catch (SqlException ex) when (ex.Number == 51047)
                { check(!await HasColumn(), name); return; }
                throw new Exception("Expected historical COGS migration rejection: " + name);
            }
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE SaleAllocation SET Quantity=0 WHERE DocumentLineId={badLine}");
            await RejectUpgrade("COGS upgrade rejects invalid historic quantity atomically");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE SaleAllocation SET Quantity=2 WHERE DocumentLineId={badLine}");
            await RejectUpgrade("COGS upgrade rejects missing historical allocation quantity rather than inventing costs");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE SaleAllocation SET Quantity=3 WHERE DocumentLineId={badLine}");
            await migrator.MigrateAsync();
            check(await Evidence() == before && await HasColumn(), "COGS upgrade retry succeeds after source evidence is repaired");
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
