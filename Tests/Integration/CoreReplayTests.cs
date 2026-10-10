using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Integration;

public static class CoreReplayTests
{
    private static T Copy<T>(T request) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(request))!;

    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 8);
        var supplier = new Party { Name = "Replay supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "Replay customer", Kind = PartyKind.Customer };
        var item = new Item { Code = "REPLAY-IN", Name = "Replay input" };
        var output = new Item { Code = "REPLAY-OUT", Name = "Replay output" };
        var stage = new ProductionStage { Name = "Replay stage" };
        db.AddRange(supplier, customer, item, output, stage);
        await db.SaveChangesAsync();

        var purchase = new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = date, Paid = 5, Notes = "original purchase", Lines = [new() { ItemId = item.Id, Quantity = 100, UnitPrice = 2 }] };
        var sale = new CreateSaleViewModel { CustomerId = customer.Id, Date = date, Paid = 5, Notes = "original sale", Lines = [new() { ItemId = item.Id, Quantity = 10, UnitPrice = 3 }] };
        var payment = new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 7, Reference = "replay payment", Notes = "original payment" };

        async Task<int> Execute(object request)
        {
            using var scope = services.CreateScope();
            var scoped = scope.ServiceProvider;
            scoped.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            return request switch
            {
                CreatePurchaseViewModel f => await scoped.GetRequiredService<PurchaseService>().Create(f),
                CreateSaleViewModel f => await scoped.GetRequiredService<SalesService>().Create(f),
                CreateProductionViewModel f => await scoped.GetRequiredService<ProductionService>().Create(f),
                CreateSortingViewModel f => await scoped.GetRequiredService<SortingService>().Create(f),
                RecordPaymentViewModel f => await scoped.GetRequiredService<LedgerService>().Pay(f),
                _ => throw new InvalidOperationException()
            };
        }

        async Task<string> Effects() => JsonSerializer.Serialize(new
        {
            Documents = await db.Documents.CountAsync(),
            Payments = await db.Set<PartyPayment>().CountAsync(),
            Ledger = await db.Set<LedgerEntry>().CountAsync(),
            Movements = await db.Set<InventoryTransaction>().CountAsync(),
            Allocations = await db.Set<SalesBatchAllocation>().CountAsync(),
            Origins = await db.Set<BatchOrigin>().CountAsync(),
            Lineage = await db.Set<BatchLineage>().CountAsync(),
            Requests = await db.Set<FinancialRequest>().CountAsync(),
            Batches = await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost }).ToListAsync()
        });

        async Task<int> Replay<T>(T form, string name)
        {
            var original = JsonSerializer.Serialize(form);
            var beforeDocuments = await db.Documents.CountAsync();
            var beforePayments = await db.Set<PartyPayment>().CountAsync();
            var results = await Task.WhenAll(Execute(Copy(form)!), Execute(Copy(form)!));
            check(results[0] == results[1] && results[0] > 0, name + " concurrent replay returns same ID");
            var effects = await Effects();
            check(await Execute(form!) == results[0] && await Execute(Copy(form)!) == results[0], name + " durable replay returns original ID");
            check(effects == await Effects() && original == JsonSerializer.Serialize(form), name + " replay preserves effects and request");
            check(await db.Documents.CountAsync() == beforeDocuments + (form is RecordPaymentViewModel ? 0 : 1)
                && await db.Set<PartyPayment>().CountAsync() == beforePayments + (form is RecordPaymentViewModel or CreatePurchaseViewModel or CreateSaleViewModel ? 1 : 0), name + " concurrent requests post once");
            return results[0];
        }

        async Task Changes<T>(T original, params (string Field, Action<T> Change)[] changes)
        {
            var before = await Effects();
            foreach (var (field, change) in changes)
            {
                var changed = Copy(original);
                change(changed);
                await reject(() => Execute(changed!), typeof(T).Name + " rejects changed " + field);
            }
            check(before == await Effects(), typeof(T).Name + " conflicting payloads have no effects");
        }

        var purchaseId = await Replay(purchase, "purchase");
        var batchId = await db.Batches.Where(x => x.DocumentLine.DocumentId == purchaseId).Select(x => x.Id).SingleAsync();
        var saleId = await Replay(sale, "sale FIFO");
        var production = new CreateProductionViewModel { Date = date, ProductionStageId = stage.Id, Notes = "production", Inputs = [new() { BatchId = batchId, Quantity = 20 }], Lines = [new() { ItemId = output.Id, Quantity = 19 }], WasteKg = 1, WasteReason = "loss", CostPerKg = .5m, OtherDirectCost = 2 };
        var sorting = new CreateSortingViewModel { Date = date, Notes = "sorting", Inputs = [new() { BatchId = batchId, Quantity = 20 }], Lines = [new() { ItemId = output.Id, Quantity = 20 }] };
        await Replay(production, "production");
        await Replay(sorting, "sorting");
        var paymentId = await Replay(payment, "collection");

        await Changes(purchase,
            ("supplier", f => f.SupplierId = customer.Id), ("date", f => f.Date = date.AddDays(1)),
            ("notes", f => f.Notes += "!"), ("paid", f => f.Paid++), ("method", f => f.PaymentMethod = PaymentMethod.BankTransfer),
            ("item", f => f.Lines[0].ItemId = output.Id), ("quantity", f => f.Lines[0].Quantity++),
            ("price", f => f.Lines[0].UnitPrice++), ("lines", f => f.Lines.Add(new() { ItemId = item.Id, Quantity = 1, UnitPrice = 2 })));
        await Changes(sale,
            ("customer", f => f.CustomerId = supplier.Id), ("date", f => f.Date = date.AddDays(1)),
            ("notes", f => f.Notes += "!"), ("paid", f => f.Paid++), ("method", f => f.PaymentMethod = PaymentMethod.BankTransfer),
            ("item", f => f.Lines[0].ItemId = output.Id), ("quantity", f => f.Lines[0].Quantity++),
            ("price", f => f.Lines[0].UnitPrice++), ("allocation mode", f => f.Lines[0].Allocations.Add(new() { BatchId = batchId, Quantity = 10 })));
        await Changes(production,
            ("date", f => f.Date = date.AddDays(1)), ("notes", f => f.Notes += "!"), ("stage", f => f.ProductionStageId = null),
            ("input batch", f => f.Inputs[0].BatchId++), ("input quantity", f => f.Inputs[0].Quantity++),
            ("output item", f => f.Lines[0].ItemId = item.Id), ("output quantity", f => f.Lines[0].Quantity++),
            ("waste", f => f.WasteKg++), ("waste reason", f => f.WasteReason += "!"),
            ("cost per kg", f => f.CostPerKg++), ("direct cost", f => f.OtherDirectCost++));
        await Changes(sorting, ("input", f => f.Inputs[0].Quantity++), ("output", f => f.Lines[0].Quantity++),
            ("cost", f => f.OtherDirectCost++), ("notes", f => f.Notes += "!"));
        await Changes(payment,
            ("party", f => f.PartyId = supplier.Id), ("document", f => f.DocumentId = saleId), ("date", f => f.Date = date.AddDays(1)),
            ("amount", f => f.Amount++), ("method", f => f.Method = PaymentMethod.BankTransfer),
            ("reference", f => f.Reference += "!"), ("notes", f => f.Notes += "!"));

        // All operation pairs, including production versus sorting with identical material fields.
        object[] forms = [purchase, sale, production, sorting, payment];
        Guid[] keys = [purchase.RequestKey, sale.RequestKey, production.RequestKey, sorting.RequestKey, payment.RequestKey];
        var beforeConflicts = await Effects();
        for (int target = 0; target < forms.Length; target++)
        {
            for (int source = 0; source < keys.Length; source++)
            {
                if (target == source) continue;
                var clone = JsonSerializer.Deserialize(JsonSerializer.Serialize(forms[target]), forms[target].GetType())!;
                clone.GetType().GetProperty("RequestKey")!.SetValue(clone, keys[source]);
                await reject(() => Execute(clone), $"operation {target} rejects operation {source} key");
            }
            var empty = JsonSerializer.Deserialize(JsonSerializer.Serialize(forms[target]), forms[target].GetType())!;
            empty.GetType().GetProperty("RequestKey")!.SetValue(empty, Guid.Empty);
            await reject(() => Execute(empty), "core operation rejects empty key " + target);
        }
        check(beforeConflicts == await Effects(), "operation conflicts and empty keys have no effects");

        var scaled = Copy(purchase);
        scaled.Paid = 5.00m;
        scaled.Lines[0].Quantity = 100.000m;
        scaled.Lines[0].UnitPrice = 2.000000m;
        check(await Execute(scaled) == purchaseId, "decimal formatting does not change replay payload");

        var manualSale = Copy(sale);
        manualSale.RequestKey = Guid.NewGuid();
        manualSale.Paid = 0;
        manualSale.Lines[0].Allocations = [new() { BatchId = batchId, Quantity = 10 }];
        var manualId = await Execute(manualSale);
        check(await Execute(Copy(manualSale)) == manualId, "manual allocation replay returns same ID");
        await Changes(manualSale, ("batch", f => f.Lines[0].Allocations[0].BatchId++), ("allocation quantity", f => f.Lines[0].Allocations[0].Quantity++));

        var failedSale = new CreateSaleViewModel { Date = date, CustomerId = customer.Id, Lines = [new() { ItemId = item.Id, Quantity = 1, UnitPrice = 3 }, new() { ItemId = item.Id, Quantity = 1000, UnitPrice = 3 }] };
        var beforeFailure = await Effects();
        await reject(() => Execute(failedSale), "failed FIFO sale rejected");
        check(beforeFailure == await Effects() && failedSale.Lines.All(x => x.Allocations.Count == 0), "failed FIFO sale rolls back and preserves request");
        failedSale.Lines[1].Quantity = 1;
        var recoveredId = await Execute(failedSale);
        check(await Execute(Copy(failedSale)) == recoveredId, "corrected failed request can reuse unconsumed key");

        await services.GetRequiredService<CancellationService>().Cancel(manualId, "Replay test");
        await services.GetRequiredService<LedgerService>().CancelPayment(paymentId, "Replay test");
        var afterCancel = await Effects();
        check(await Execute(manualSale) == manualId && await Execute(payment) == paymentId && afterCancel == await Effects(), "cancelled operations replay original IDs without reposting");

        supplier.IsActive = false;
        customer.IsActive = false;
        stage.IsActive = false;
        await db.SaveChangesAsync();
        check(await Execute(purchase) == purchaseId && await Execute(sale) == saleId && await Execute(payment) == paymentId,
            "replay precedes current party validation");
        check(await Execute(production) > 0, "replay precedes current stage validation");

        // No lossless original payload exists for records created before request fingerprints.
        var registry = await db.Set<FinancialRequest>().SingleAsync(x => x.RequestKey == purchase.RequestKey);
        db.Remove(registry);
        await db.SaveChangesAsync();
        await reject(() => Execute(purchase), "legacy document key cannot silently replay without fingerprint");
        var legacyPayment = await db.Set<PartyPayment>().AsNoTracking().OrderBy(x => x.Id).FirstAsync(x => !db.Set<FinancialRequest>().Any(r => r.RequestKey == x.RequestKey));
        await reject(() => Execute(new RecordPaymentViewModel { RequestKey = legacyPayment.RequestKey, PartyId = legacyPayment.PartyId, DocumentId = legacyPayment.DocumentId, Date = legacyPayment.Date, Amount = legacyPayment.Amount, Method = legacyPayment.Method, Reference = legacyPayment.Reference, Notes = legacyPayment.Notes }), "internal or legacy payment key cannot be claimed by collection");
        var wrongOperation = Copy(payment);
        wrongOperation.RequestKey = purchase.RequestKey;
        await reject(() => Execute(wrongOperation), "legacy document key is reserved across operations");
    }
}
