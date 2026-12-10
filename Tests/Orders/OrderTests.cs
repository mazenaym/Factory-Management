using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Orders;

// TASK-056: quotations, sales orders, purchase orders and partial fulfilment.
public static class OrderTests
{
    private const string Previous = "20261209215532_AttendanceDailyRegister";

    // dotnet run -- --self-test-orders: only the TASK-056 checks (each group creates and drops its own database).
    public static async Task RunStandalone(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.GetConnectionString()!;
        var count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine("PASS: " + name);
            count++;
        }
        async Task Reject(Func<Task> fn, string name)
        {
            try { await fn(); }
            catch (BusinessException) { Check(true, name); return; }
            throw new Exception("Expected rejection: " + name);
        }
        await RunIsolated(provider, connection, Check, Reject);
        Console.WriteLine($"{count} order checks passed.");
    }

    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        Authorization((ok, name) => check(ok, "Orders auth: " + name));
        Fingerprints((ok, name) => check(ok, "Orders fingerprint: " + name));
        await Isolated(provider, connection, "Orders", (db, sp) => Operational(db, sp, (ok, name) => check(ok, "Orders: " + name), (a, name) => reject(a, "Orders: " + name)));
        await Isolated(provider, connection, "OrdersRace", (db, sp) => Concurrency(db, provider, (ok, name) => check(ok, "Orders concurrency: " + name)));
        await Isolated(provider, connection, "OrdersMigration", (db, sp) => Migration(db, sp, (ok, name) => check(ok, "Orders migration: " + name)), migrate: false);
    }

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

    private static void Authorization(Action<bool, string> check)
    {
        foreach (var type in new[] { typeof(Controllers.QuotationsController), typeof(Controllers.SalesOrdersController), typeof(Controllers.PurchaseOrdersController), typeof(Controllers.OrderControllerBase) })
            check(type.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Any(x => x.Policy == "Finance")
                && !type.GetMethods().Any(m => m.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).Length > 0),
                type.Name + " is Admin/Owner only (Employee is blocked)");
    }

    // Lines without an order link must hash exactly like before TASK-056, so old request keys keep replaying.
    private static void Fingerprints(Action<bool, string> check)
    {
        var legacy = RequestFingerprint.Hash(new { Lines = new[] { new { ItemId = 3, Quantity = 10m, UnitPrice = 5m, Allocations = new List<BatchAllocationViewModel>(), DiscountPercent = (decimal?)null, DiscountAmount = 0m } } });
        var current = RequestFingerprint.Hash(new { Lines = new[] { new SaleLineViewModel { ItemId = 3, Quantity = 10, UnitPrice = 5 } } });
        var linked = RequestFingerprint.Hash(new { Lines = new[] { new SaleLineViewModel { ItemId = 3, Quantity = 10, UnitPrice = 5, SalesOrderLineId = 7 } } });
        check(legacy == current, "sale line without an order link keeps its legacy hash");
        check(linked != current, "an order link is part of the request fingerprint");
        var legacyPurchase = RequestFingerprint.Hash(new { Lines = new[] { new { ItemId = 3, Quantity = 10m, UnitPrice = 5m, DiscountPercent = (decimal?)null, DiscountAmount = 0m } } });
        check(legacyPurchase == RequestFingerprint.Hash(new { Lines = new[] { new PurchaseLineViewModel { ItemId = 3, Quantity = 10, UnitPrice = 5 } } }), "purchase line without an order link keeps its legacy hash");
    }

    private static async Task Operational(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var today = BusinessClock.Today;
        var supplier = new Party { Name = "OR Supplier", Kind = PartyKind.Supplier };
        var otherSupplier = new Party { Name = "OR Supplier 2", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "OR Customer", Kind = PartyKind.Customer };
        var otherCustomer = new Party { Name = "OR Customer 2", Kind = PartyKind.Customer };
        var a = new Item { Code = "OR-A", Name = "OR flakes", Stage = MaterialStage.Crushed };
        var b = new Item { Code = "OR-B", Name = "OR mixed", Stage = MaterialStage.Mixed };
        db.AddRange(supplier, otherSupplier, customer, otherCustomer, a, b);
        await db.SaveChangesAsync();
        var orders = sp.GetRequiredService<OrderService>();
        var read = sp.GetRequiredService<OrderReadService>();
        var sales = sp.GetRequiredService<SalesService>();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var cancellations = sp.GetRequiredService<CancellationService>();
        var lists = sp.GetRequiredService<PriceListService>();

        async Task<string> Footprint()
        {
            db.ChangeTracker.Clear();
            return string.Join("|", await db.Set<InventoryTransaction>().CountAsync(), await db.Set<LedgerEntry>().CountAsync(), await db.Set<CashTransaction>().CountAsync(),
                await db.Set<JournalEntry>().CountAsync(), await db.Documents.CountAsync(), await db.Batches.SumAsync(x => x.AvailableKg), await db.Set<PartyPayment>().CountAsync(), await db.Batches.CountAsync());
        }
        async Task<OrderStatus> Status(int id) { db.ChangeTracker.Clear(); return await db.Set<OrderHeader>().AsNoTracking().Where(x => x.Id == id).Select(x => x.Status).SingleAsync(); }
        async Task<string> Version(int id) { db.ChangeTracker.Clear(); return Convert.ToBase64String(await db.Set<OrderHeader>().AsNoTracking().Where(x => x.Id == id).Select(x => x.Version).SingleAsync()); }
        async Task<List<OrderLine>> Lines(int id) { db.ChangeTracker.Clear(); return await db.Set<OrderLine>().AsNoTracking().Where(x => x.OrderId == id).OrderBy(x => x.Id).ToListAsync(); }
        async Task<OrderHeader> Header(int id) { db.ChangeTracker.Clear(); return await db.Set<OrderHeader>().AsNoTracking().SingleAsync(x => x.Id == id); }
        async Task<decimal> Done(OrderKind kind, int id) => (await read.Details(kind, id))!.FulfilledKg;
        OrderFormViewModel Form(int partyId, params (Item Item, decimal Kg, decimal? Price)[] lines) => new()
        {
            Date = today, PartyId = partyId, ValidUntil = today.AddDays(10), ExpectedDate = today.AddDays(5),
            Lines = lines.Select(x => new OrderLineInput { ItemId = x.Item.Id, OrderedKg = x.Kg, UnitPrice = x.Price }).ToList()
        };
        async Task Act(OrderKind kind, int id, OrderAction action, string? reason = null) => await orders.Act(kind, id, action, await Version(id), reason);
        async Task<int> Confirmed(OrderKind kind, int partyId, params (Item Item, decimal Kg, decimal? Price)[] lines)
        {
            var id = await orders.Save(kind, Form(partyId, lines));
            await Act(kind, id, OrderAction.Confirm);
            return id;
        }
        async Task<int> Invoice(Party customerParty, int orderLineId, Item item, decimal kg, decimal price = 20, Guid? key = null) =>
            await sales.Create(new CreateSaleViewModel { RequestKey = key ?? Guid.NewGuid(), CustomerId = customerParty.Id, Date = today, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price, SalesOrderLineId = orderLineId }] });
        async Task<int> Receipt(Party supplierParty, int orderLineId, Item item, decimal kg) =>
            await purchases.Create(new CreatePurchaseViewModel { SupplierId = supplierParty.Id, Date = today, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = 9, PurchaseOrderLineId = orderLineId }] });

        // Stock: A 1000 kg @ 10, B 200 kg @ 4.
        await purchases.Create(new() { Date = today.AddDays(-1), SupplierId = supplier.Id, Lines = [new() { ItemId = a.Id, Quantity = 1000, UnitPrice = 10 }] });
        await purchases.Create(new() { Date = today.AddDays(-1), SupplierId = supplier.Id, Lines = [new() { ItemId = b.Id, Quantity = 200, UnitPrice = 4 }] });
        var baseline = await Footprint();
        check((await orders.Settings()).OverDeliveryTolerancePercent == 0, "over-delivery tolerance defaults to 0");

        // ---------------------------------------------------------------- quotations
        var q1Form = Form(customer.Id, (a, 100, 20), (b, 50, 30));
        q1Form.Lines[0].DiscountPercent = 10;
        q1Form.DocumentDiscountAmount = 5;
        var q1 = await orders.Save(OrderKind.Quotation, q1Form);
        var q1Header = await Header(q1);
        check(q1Header.Number.StartsWith("QTN-") && q1Header.Status == OrderStatus.Draft && q1Header.GrossTotal == 3500 && q1Header.LineDiscountTotal == 200 && q1Header.DocumentDiscountAmount == 5 && q1Header.Total == 3295,
            "quotation stores gross 3500, line discount 200, header discount 5 and NET 3295 (TASK-054 rules)");
        check(await orders.Save(OrderKind.Quotation, q1Form) == q1 && await db.Set<Quotation>().CountAsync() == 1, "replaying the same request key returns the same quotation");
        var changed = Form(customer.Id, (a, 101, 20));
        changed.RequestKey = q1Form.RequestKey;
        await reject(() => orders.Save(OrderKind.Quotation, changed), "same request key with a different payload is rejected");
        await reject(() => orders.Save(OrderKind.Quotation, Form(supplier.Id, (a, 1, 1))), "a quotation needs a customer, not a supplier");
        await reject(() => orders.Save(OrderKind.PurchaseOrder, Form(customer.Id, (a, 1, 1))), "a purchase order needs a supplier");
        var noValidity = Form(customer.Id, (a, 1, 1)); noValidity.ValidUntil = null;
        await reject(() => orders.Save(OrderKind.Quotation, noValidity), "a quotation needs a validity date");
        var backwards = Form(customer.Id, (a, 1, 1)); backwards.ValidUntil = today.AddDays(-1);
        await reject(() => orders.Save(OrderKind.Quotation, backwards), "validity before the quotation date is rejected");
        await reject(() => orders.Save(OrderKind.Quotation, Form(customer.Id, (a, 0, 1))), "zero quantity rejected");
        await reject(() => orders.Save(OrderKind.Quotation, Form(customer.Id, (b, 5, null))), "no price and no price list rejected");

        // Price list source: a blank price takes the list price and records the list.
        var listId = await lists.Save(new EditPriceListViewModel { Name = "OR sales", Kind = PriceListKind.Sales, IsDefault = true, Rows = [new() { ItemId = a.Id, PricePerKg = 21, MinQuantityKg = 0 }] });
        var q2 = await orders.Save(OrderKind.Quotation, Form(customer.Id, (a, 10, null)));
        var q2Header = await Header(q2);
        check((await Lines(q2)).Single().UnitPrice == 21 && q2Header.PriceListId == listId && q2Header.Total == 210, "blank price uses the price list and keeps it as the source");

        await reject(() => Act(OrderKind.Quotation, q1, OrderAction.Accept), "Draft quotation cannot be accepted before it is sent");
        await reject(() => Act(OrderKind.Quotation, q1, OrderAction.Confirm), "a quotation has no Confirm action");
        await reject(() => orders.ConvertQuotation(q1, Guid.NewGuid(), null), "conversion needs the row version");
        await reject(async () => await orders.ConvertQuotation(q1, Guid.NewGuid(), await Version(q1)), "a Draft quotation cannot be converted");
        await Act(OrderKind.Quotation, q1, OrderAction.Send);
        check(await Status(q1) == OrderStatus.Sent, "Draft -> Sent");
        await reject(() => Act(OrderKind.Quotation, q1, OrderAction.Send), "a Sent quotation cannot be sent again");
        var sentEdit = await read.Form(OrderKind.Quotation, q1);
        await reject(() => orders.Save(OrderKind.Quotation, sentEdit!), "edit is Draft only");
        var stale = false;
        try { await orders.Act(OrderKind.Quotation, q1, OrderAction.Accept, "AAAAAAAAAAA=", null); } catch (DbUpdateConcurrencyException) { stale = true; }
        check(stale && await Status(q1) == OrderStatus.Sent, "a stale row version is a concurrency conflict and changes nothing");
        await Act(OrderKind.Quotation, q1, OrderAction.Accept);
        check(await Status(q1) == OrderStatus.Accepted, "Sent -> Accepted");
        await reject(() => Act(OrderKind.Quotation, q1, OrderAction.Reject, "late"), "an Accepted quotation cannot be rejected");

        var q3 = await orders.Save(OrderKind.Quotation, Form(customer.Id, (a, 5, 20)));
        await Act(OrderKind.Quotation, q3, OrderAction.Send);
        await reject(() => Act(OrderKind.Quotation, q3, OrderAction.Reject), "rejecting a quotation needs a reason");
        await Act(OrderKind.Quotation, q3, OrderAction.Reject, "السعر مرتفع");
        check(await Status(q3) == OrderStatus.Rejected && (await Header(q3)).CloseReason == "السعر مرتفع", "Sent -> Rejected with the reason");
        await reject(() => Act(OrderKind.Quotation, q3, OrderAction.Accept), "Rejected is final");

        // Auto-expiry on read: a Sent quotation past ValidUntil becomes Expired when the list is read.
        var q4 = await orders.Save(OrderKind.Quotation, Form(customer.Id, (a, 5, 20)));
        await Act(OrderKind.Quotation, q4, OrderAction.Send);
        await db.Database.ExecuteSqlRawAsync("UPDATE [Orders] SET [Date]=DATEADD(day,-5,[Date]), [ValidUntil]=DATEADD(day,-1,[Date]) WHERE [Id]={0}", q4);
        db.ChangeTracker.Clear();
        check((await read.List(OrderKind.Quotation, null, null, null, null, null, 1)).Rows.Single(x => x.Id == q4).Status == OrderStatus.Expired, "a Sent quotation past ValidUntil expires on read");
        await reject(() => Act(OrderKind.Quotation, q4, OrderAction.Accept), "an Expired quotation cannot be accepted");
        await reject(async () => await orders.ConvertQuotation(q4, Guid.NewGuid(), await Version(q4)), "an Expired quotation cannot be converted");
        var q5 = await orders.Save(OrderKind.Quotation, Form(customer.Id, (a, 5, 20)));
        await db.Database.ExecuteSqlRawAsync("UPDATE [Orders] SET [Date]=DATEADD(day,-5,[Date]), [ValidUntil]=DATEADD(day,-1,[Date]) WHERE [Id]={0}", q5);
        db.ChangeTracker.Clear();
        await reject(() => Act(OrderKind.Quotation, q5, OrderAction.Send), "an out-of-date quotation cannot be sent");
        var q6 = await orders.Save(OrderKind.Quotation, Form(customer.Id, (a, 5, 20)));
        var q6Form = (await read.Form(OrderKind.Quotation, q6))!; q6Form.ValidUntil = today.AddDays(3);
        await orders.Save(OrderKind.Quotation, q6Form);
        await Act(OrderKind.Quotation, q6, OrderAction.Send);

        // Conversion: copies the lines, locks the quotation, replays idempotently.
        var key = Guid.NewGuid();
        var convertVersion = await Version(q1);
        var so1 = await orders.ConvertQuotation(q1, key, convertVersion);
        var so1Header = await Header(so1);
        var so1Lines = await Lines(so1);
        check(so1Header is SalesOrder { QuotationId: var from } && from == q1 && so1Header.Status == OrderStatus.Draft && so1Header.Number.StartsWith("SO-") && so1Header.Total == 3295
            && so1Lines.Count == 2 && so1Lines[0].OrderedKg == 100 && so1Lines[0].UnitPrice == 20 && so1Lines[0].DiscountPercent == 10 && so1Lines[1].OrderedKg == 50, "conversion copies the lines, prices, discounts and totals into a Draft sales order");
        check(await Status(q1) == OrderStatus.Converted && ((Quotation)await Header(q1)).ConvertedSalesOrderId == so1, "the quotation is locked as Converted");
        check(await orders.ConvertQuotation(q1, key, convertVersion) == so1 && await db.Set<SalesOrder>().CountAsync() == 1, "replaying the conversion returns the same order");
        await reject(async () => await orders.ConvertQuotation(q1, Guid.NewGuid(), await Version(q1)), "a Converted quotation cannot be converted again");
        await reject(() => Act(OrderKind.Quotation, q1, OrderAction.Reject, "x"), "a Converted quotation is locked");

        // ---------------------------------------------------------------- sales order: draft edit, confirm, no side effects
        var so1Edit = (await read.Form(OrderKind.SalesOrder, so1))!;
        so1Edit.Lines.RemoveAt(1);
        so1Edit.ExpectedDate = today.AddDays(3);
        await orders.Save(OrderKind.SalesOrder, so1Edit);
        so1Header = await Header(so1);
        check((await Lines(so1)).Count == 1 && so1Header.Total == 1795 && so1Header.ExpectedDate == today.AddDays(3), "Draft order edit removes a line and recalculates (2000 - 200 - 5 header)");
        var so1Line = (await Lines(so1)).Single();
        await reject(() => Invoice(customer, so1Line.Id, a, 10), "a Draft order cannot be invoiced");
        await Act(OrderKind.SalesOrder, so1, OrderAction.Confirm);
        check(await Status(so1) == OrderStatus.Confirmed, "Draft -> Confirmed");
        await reject(async () => await orders.Save(OrderKind.SalesOrder, (await read.Form(OrderKind.SalesOrder, so1))!), "a confirmed order is not editable freely");
        await reject(() => Act(OrderKind.SalesOrder, so1, OrderAction.Confirm), "Confirmed cannot be confirmed again");
        await reject(() => Act(OrderKind.SalesOrder, so1, OrderAction.Send), "a sales order has no Send action");
        check(await Footprint() == baseline, "quotations and orders never touch stock, ledger, cash, payments or the GL");

        // ---------------------------------------------------------------- partial and multiple fulfilment (ordered 100 kg)
        var inv1 = await Invoice(customer, so1Line.Id, a, 40);
        check(await Status(so1) == OrderStatus.PartiallyFulfilled && await Done(OrderKind.SalesOrder, so1) == 40, "first partial invoice: PartiallyFulfilled, delivered 40, remaining 60");
        var details = (await read.Details(OrderKind.SalesOrder, so1))!;
        check(details.Lines.Single().RemainingKg == 60 && details.Documents.Single().Id == inv1 && details.Percent == 40, "details show ordered / delivered / remaining and the linked invoice");
        var link = await db.Set<DocumentLineOrderLink>().AsNoTracking().SingleAsync();
        check(link.SalesOrderLineId == so1Line.Id && link.PurchaseOrderLineId == null, "the invoice line keeps SalesOrderLineId");
        await reject(() => Invoice(customer, so1Line.Id, a, 61), "an invoice above the remaining quantity is rejected");
        await reject(() => Invoice(otherCustomer, so1Line.Id, a, 10), "an invoice for another customer cannot use the order");
        await reject(() => Invoice(customer, so1Line.Id, b, 10), "an invoice line with another item cannot use the order line");
        await reject(() => sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = today, Lines = [new() { ItemId = a.Id, Quantity = 1, UnitPrice = 1, SalesOrderLineId = 999999 }] }), "an unknown order line is rejected");
        try { await Invoice(customer, so1Line.Id, a, 61); } catch (BusinessException e) { check(e.Message.Contains("تتجاوز") && e.Message.Contains("المتبقي"), "the over-quantity message is Arabic and names the remaining quantity"); }
        check(await Done(OrderKind.SalesOrder, so1) == 40 && await Status(so1) == OrderStatus.PartiallyFulfilled, "rejected invoices leave the order unchanged");

        await reject(() => orders.SaveTolerance(101), "tolerance above 100% rejected");
        await orders.SaveTolerance(5);
        await reject(() => Invoice(customer, so1Line.Id, a, 66), "tolerance 5%: 40 + 66 exceeds 105");
        var inv2 = await Invoice(customer, so1Line.Id, a, 65);
        check(await Done(OrderKind.SalesOrder, so1) == 105 && await Status(so1) == OrderStatus.Fulfilled, "tolerance 5% accepts up to 105 kg and fulfils the order");
        await reject(() => Invoice(customer, so1Line.Id, a, 1), "a Fulfilled order accepts no more invoices");
        await cancellations.Cancel(inv2, "اختبار");
        check(await Done(OrderKind.SalesOrder, so1) == 40 && await Status(so1) == OrderStatus.PartiallyFulfilled, "cancelling the invoice restores the open quantity and the status");
        await orders.SaveTolerance(0);
        await reject(() => Invoice(customer, so1Line.Id, a, 61), "tolerance back to 0");
        var inv3 = await Invoice(customer, so1Line.Id, a, 60);
        check(await Done(OrderKind.SalesOrder, so1) == 100 && await Status(so1) == OrderStatus.Fulfilled, "second partial invoice completes the order");
        await cancellations.Cancel(inv1, "اختبار");
        check(await Done(OrderKind.SalesOrder, so1) == 60 && await Status(so1) == OrderStatus.PartiallyFulfilled, "cancelling an earlier invoice reopens its quantity");
        var replayKey = Guid.NewGuid();
        var replay = await Invoice(customer, so1Line.Id, a, 10, key: replayKey);
        check(await Invoice(customer, so1Line.Id, a, 10, key: replayKey) == replay && await Done(OrderKind.SalesOrder, so1) == 70, "replaying an invoice request does not count the quantity twice");
        await reject(() => Invoice(customer, so1Line.Id, a, 11, key: replayKey), "replay with a different payload is rejected");
        await reject(() => Act(OrderKind.SalesOrder, so1, OrderAction.Cancel, "x"), "an order with delivered quantity cannot be cancelled");
        await reject(() => Act(OrderKind.SalesOrder, so1, OrderAction.Close), "closing with a remaining quantity needs a reason");
        await Act(OrderKind.SalesOrder, so1, OrderAction.Close, "العميل ألغى الباقي");
        check(await Status(so1) == OrderStatus.Closed && (await Header(so1)).CloseReason == "العميل ألغى الباقي", "Close with a reason");
        await reject(() => Invoice(customer, so1Line.Id, a, 5), "a Closed order accepts no invoices");
        await reject(() => Act(OrderKind.SalesOrder, so1, OrderAction.Cancel, "x"), "a Closed order cannot be cancelled");
        await cancellations.Cancel(replay, "اختبار");
        check(await Status(so1) == OrderStatus.Closed, "cancelling an invoice never reopens a Closed order");
        check((await db.Set<OrderChangeLog>().AsNoTracking().Where(x => x.OrderId == so1).Select(x => x.Action).ToListAsync()).Contains("Close"), "every transition is audited");

        // Tolerance on a second order (B, 100 kg).
        var so2 = await Confirmed(OrderKind.SalesOrder, customer.Id, (b, 100, 30));
        var so2Line = (await Lines(so2)).Single();
        await orders.SaveTolerance(5);
        await reject(() => Invoice(customer, so2Line.Id, b, 106, 30), "106 kg exceeds 100 + 5%");
        await Invoice(customer, so2Line.Id, b, 105, 30);
        check(await Status(so2) == OrderStatus.Fulfilled, "105 kg fulfils a 100 kg order at 5% tolerance");
        await orders.SaveTolerance(0);

        // Amend a confirmed order.
        var so3 = await Confirmed(OrderKind.SalesOrder, customer.Id, (a, 100, 20), (b, 50, 30));
        var so3Lines = await Lines(so3);
        await Invoice(customer, so3Lines[0].Id, a, 40);
        AmendOrderViewModel Amend(string reason, params (int LineId, decimal Kg, decimal Price)[] lines) => new() { Reason = reason, Lines = lines.Select(x => new AmendLineInput { LineId = x.LineId, OrderedKg = x.Kg, UnitPrice = x.Price }).ToList() };
        async Task Amended(AmendOrderViewModel f) { f.Version = await Version(so3); await orders.Amend(OrderKind.SalesOrder, so3, f); }
        await reject(() => Amended(Amend("خفض", (so3Lines[0].Id, 30, 20))), "quantity cannot go below the delivered 40 kg");
        await reject(() => Amended(Amend("زيادة", (so3Lines[0].Id, 120, 20))), "quantity cannot increase after confirmation");
        await reject(() => Amended(Amend("سعر", (so3Lines[0].Id, 100, 25))), "price of a delivered line is locked");
        await reject(() => Amended(Amend("", (so3Lines[1].Id, 50, 35))), "an amendment needs a reason");
        await reject(() => Amended(Amend("بلا تغيير", (so3Lines[0].Id, 100, 20))), "an amendment without changes is rejected");
        await Amended(Amend("تحديث السعر", (so3Lines[1].Id, 50, 35)));
        check((await Header(so3)).Total == 3750 && (await Lines(so3))[1].UnitPrice == 35, "price change on an undelivered line recalculates the order total (2000 + 1750)");
        await Amended(Amend("خفض الكمية", (so3Lines[0].Id, 50, 20)));
        check((await Header(so3)).Total == 2750 && (await Lines(so3))[0].OrderedKg == 50 && await Status(so3) == OrderStatus.PartiallyFulfilled, "quantity reduced to 50 kg (>= 40 delivered): total 1000 + 1750");
        await Amended(Amend("خفض إلى المنفذ", (so3Lines[0].Id, 40, 20)));
        check((await Lines(so3))[0].OrderedKg == 40 && await Status(so3) == OrderStatus.PartiallyFulfilled, "line reduced to the delivered quantity while another line is still open");
        var amendLog = await db.Set<OrderChangeLog>().AsNoTracking().Where(x => x.OrderId == so3 && x.Action == "Amend").ToListAsync();
        check(amendLog.Count == 3 && amendLog.All(x => x.Reason != "" && x.Field != "" && x.OrderLineId != null) && amendLog.Any(x => x.Field == "UnitPrice" && x.OldValue == "30" && x.NewValue == "35"), "every amendment is audited with its reason, field, old and new value");
        await Invoice(customer, so3Lines[1].Id, b, 50, 35);
        check(await Status(so3) == OrderStatus.Fulfilled, "delivering the last line fulfils the order");
        await reject(() => Amended(Amend("بعد الاكتمال", (so3Lines[0].Id, 40, 21))), "a Fulfilled order cannot be amended");

        // Cancel an untouched confirmed order, and stock validation at posting time.
        var so4 = await Confirmed(OrderKind.SalesOrder, customer.Id, (a, 10, 20));
        await reject(() => Act(OrderKind.SalesOrder, so4, OrderAction.Cancel), "cancelling needs a reason");
        await Act(OrderKind.SalesOrder, so4, OrderAction.Cancel, "طلب العميل");
        check(await Status(so4) == OrderStatus.Cancelled, "Confirmed order without deliveries -> Cancelled");
        await reject(() => Act(OrderKind.SalesOrder, so4, OrderAction.Confirm), "a Cancelled order is final");
        var so6 = await Confirmed(OrderKind.SalesOrder, customer.Id, (a, 5000, 20));
        var stockBefore = await Footprint();
        await reject(async () => await Invoice(customer, (await Lines(so6)).Single().Id, a, 3000), "the order does not reserve stock: posting still validates the available balance");
        check(await Done(OrderKind.SalesOrder, so6) == 0 && await Status(so6) == OrderStatus.Confirmed && await Footprint() == stockBefore, "a failed posting changes neither the order nor the stock");
        var so6Draft = await orders.Save(OrderKind.SalesOrder, Form(customer.Id, (b, 1, 1)));
        await Act(OrderKind.SalesOrder, so6Draft, OrderAction.Cancel, "مسودة ملغاة");
        check(await Status(so6Draft) == OrderStatus.Cancelled, "a Draft order can be cancelled");

        // Prefill from the order.
        var so5 = await Confirmed(OrderKind.SalesOrder, customer.Id, (a, 100, 20));
        await Invoice(customer, (await Lines(so5)).Single().Id, a, 30);
        var prefill = await read.Prefill(OrderKind.SalesOrder, so5);
        check(prefill.PartyId == customer.Id && prefill.Lines.Single().Quantity == 70 && prefill.Lines.Single().UnitPrice == 20 && prefill.Banner.Lines.Single().FulfilledKg == 30, "prefill carries party, remaining quantity, price and the fulfilment banner");
        await reject(() => read.Prefill(OrderKind.SalesOrder, so1), "a Closed order cannot be prefilled");
        check((await read.LinkOf(inv3))?.Id == so1, "an invoice shows the order it fulfils");

        // ---------------------------------------------------------------- purchase orders
        var po1 = await Confirmed(OrderKind.PurchaseOrder, supplier.Id, (a, 500, 9));
        var po1Line = (await Lines(po1)).Single();
        var r1 = await Receipt(supplier, po1Line.Id, a, 300);
        check(await Status(po1) == OrderStatus.PartiallyFulfilled && await Done(OrderKind.PurchaseOrder, po1) == 300, "purchase order: first receipt of 300 kg is PartiallyFulfilled");
        await reject(() => Receipt(supplier, po1Line.Id, a, 201), "a receipt above the remaining 200 kg is rejected");
        await reject(() => Receipt(otherSupplier, po1Line.Id, a, 10), "a receipt from another supplier is rejected");
        await reject(() => sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = today, Lines = [new() { ItemId = a.Id, Quantity = 1, UnitPrice = 1, SalesOrderLineId = po1Line.Id }] }), "a purchase order line cannot fulfil a sale");
        await Receipt(supplier, po1Line.Id, a, 200);
        check(await Status(po1) == OrderStatus.Fulfilled, "second receipt fulfils the purchase order");
        await cancellations.Cancel(r1, "اختبار");
        check(await Done(OrderKind.PurchaseOrder, po1) == 200 && await Status(po1) == OrderStatus.PartiallyFulfilled, "cancelling a receipt restores the open quantity");
        var poLink = await db.Set<DocumentLineOrderLink>().AsNoTracking().Where(x => x.PurchaseOrderLineId == po1Line.Id).CountAsync();
        check(poLink == 2, "receipt lines keep PurchaseOrderLineId (cancelled receipts keep their link as evidence)");

        // ---------------------------------------------------------------- committed vs available, shortfall report, dashboard
        var so8 = await Confirmed(OrderKind.SalesOrder, customer.Id, (b, 500, 30));
        var late = new OrderFormViewModel { Date = today.AddDays(-3), PartyId = customer.Id, ExpectedDate = today.AddDays(-1), Lines = [new() { ItemId = a.Id, OrderedKg = 10, UnitPrice = 20 }] };
        var so9 = await orders.Save(OrderKind.SalesOrder, late);
        await Act(OrderKind.SalesOrder, so9, OrderAction.Confirm);
        var details8 = (await read.Details(OrderKind.SalesOrder, so8))!;
        check(details8.Lines.Single().CommittedKg == 500 && details8.Lines.Single().AvailableKg == 45, "order screen shows committed 500 kg vs 45 kg available");
        var shortfall = await read.Shortfall();
        var bItem = shortfall.Items.Single(x => x.ItemId == b.Id);
        check(bItem.CommittedKg == 500 && bItem.AvailableKg == 45 && bItem.ShortKg == 455 && shortfall.Rows.Any(x => x.OrderId == so8 && x.ShortKg == 455), "shortfall report: item B short by 455 kg and the order is listed");
        var aStock = await db.Batches.Where(x => x.ItemId == a.Id).SumAsync(x => x.AvailableKg);
        var aItem = shortfall.Items.Single(x => x.ItemId == a.Id);
        check(aItem.AvailableKg == aStock && aItem.ShortKg == Math.Max(0, aItem.CommittedKg - aStock) && aItem.Orders == 3, "shortfall report covers every open order of item A (so5, so6, so9)");
        var dash = await read.Dashboard();
        check(dash.OpenSalesOrders == 4 && dash.LateDeliveries == 1 && dash.OpenPurchaseOrders == 1 && dash.ExpiringQuotations == 1, "dashboard: 4 open sales orders, 1 late delivery, 1 open purchase order, 1 expiring quotation");
        var lateList = await read.List(OrderKind.SalesOrder, null, null, null, null, "late", 1);
        check(lateList.Rows.Count == 1 && lateList.Rows[0].Id == so9 && lateList.Rows[0].IsLate, "the late filter lists the late order");
        check((await read.List(OrderKind.SalesOrder, OrderStatus.Cancelled, null, null, null, null, 1)).Rows.Count == 2 && (await read.List(OrderKind.PurchaseOrder, null, "OR Supplier", null, null, null, 1)).Rows.Count == 1, "status and search filters");

        // ---------------------------------------------------------------- database guards
        var bad = new Quotation { Number = "QTN-BAD", RequestKey = Guid.NewGuid(), Date = today, PartyId = customer.Id, Status = OrderStatus.Confirmed };
        db.Add(bad);
        var rejectedByDb = false;
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { rejectedByDb = true; }
        db.ChangeTracker.Clear();
        check(rejectedByDb, "the database refuses a quotation with an order-only status");
        db.Add(new DocumentLineOrderLink { DocumentLineId = (await db.Set<MaterialDocumentLine>().AsNoTracking().FirstAsync()).Id });
        rejectedByDb = false;
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { rejectedByDb = true; }
        db.ChangeTracker.Clear();
        check(rejectedByDb, "the database refuses a link without an order line");
        check((await db.Set<DocumentLineOrderLink>().AsNoTracking().Select(x => x.DocumentLineId).Distinct().CountAsync()) == await db.Set<DocumentLineOrderLink>().CountAsync(), "one link per document line");
    }

    // Two invoices racing for the same order line: the posting lock serializes them and the order is never over-delivered.
    private static async Task Concurrency(ApplicationDbContext db, IServiceProvider provider, Action<bool, string> check)
    {
        var today = BusinessClock.Today;
        var supplier = new Party { Name = "ORC Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "ORC Customer", Kind = PartyKind.Customer };
        var item = new Item { Code = "ORC-1", Name = "ORC flakes", Stage = MaterialStage.Crushed };
        db.AddRange(supplier, customer, item);
        await db.SaveChangesAsync();
        IServiceScope Scope() { var scope = provider.CreateScope(); scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString()); return scope; }
        int lineId;
        using (var setup = Scope())
        {
            var s = setup.ServiceProvider;
            await s.GetRequiredService<PurchaseService>().Create(new() { Date = today.AddDays(-1), SupplierId = supplier.Id, Lines = [new() { ItemId = item.Id, Quantity = 1000, UnitPrice = 5 }] });
            var orders = s.GetRequiredService<OrderService>();
            var id = await orders.Save(OrderKind.SalesOrder, new OrderFormViewModel { Date = today, PartyId = customer.Id, Lines = [new() { ItemId = item.Id, OrderedKg = 100, UnitPrice = 9 }] });
            var version = Convert.ToBase64String(await s.GetRequiredService<ApplicationDbContext>().Set<OrderHeader>().AsNoTracking().Where(x => x.Id == id).Select(x => x.Version).SingleAsync());
            await orders.Act(OrderKind.SalesOrder, id, OrderAction.Confirm, version, null);
            lineId = await s.GetRequiredService<ApplicationDbContext>().Set<OrderLine>().AsNoTracking().Where(x => x.OrderId == id).Select(x => x.Id).SingleAsync();
        }
        async Task<bool> Compete(decimal kg)
        {
            using var scope = Scope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = today, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = 9, SalesOrderLineId = lineId }] });
                return true;
            }
            catch (BusinessException) { return false; }
        }
        var results = await Task.WhenAll(Compete(60), Compete(60));
        db.ChangeTracker.Clear();
        var fulfilled = await db.Set<DocumentLineOrderLink>().AsNoTracking().Where(x => x.SalesOrderLineId == lineId && x.DocumentLine.Document.Status == DocumentStatus.Finalized).SumAsync(x => x.DocumentLine.Quantity);
        var status = await db.Set<OrderHeader>().AsNoTracking().Where(x => x.Lines.Any(l => l.Id == lineId)).Select(x => x.Status).SingleAsync();
        check(results.Count(x => x) == 1 && fulfilled == 60 && status == OrderStatus.PartiallyFulfilled, "of two concurrent 60 kg invoices against a 100 kg order line exactly one posts");
        var more = await Task.WhenAll(Compete(20), Compete(20), Compete(20));
        db.ChangeTracker.Clear();
        fulfilled = await db.Set<DocumentLineOrderLink>().AsNoTracking().Where(x => x.SalesOrderLineId == lineId && x.DocumentLine.Document.Status == DocumentStatus.Finalized).SumAsync(x => x.DocumentLine.Quantity);
        check(more.Count(x => x) == 2 && fulfilled == 100, "three concurrent 20 kg invoices fill the remaining 40 kg and never exceed the order");
        check(await db.Batches.AsNoTracking().SumAsync(x => x.AvailableKg) == 900, "stock matches the posted invoices");
    }

    // A populated database upgrades unchanged; downgrade is allowed without orders and refused with them.
    private static async Task Migration(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check)
    {
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(Previous);
        var customer = new Party { Name = "Legacy order customer", Kind = PartyKind.Customer };
        db.Add(customer); await db.SaveChangesAsync();
        var doc = new MaterialDocument { Kind = DocumentKind.Sale, Status = DocumentStatus.Finalized, Number = "SAL-LEG-O", RequestKey = Guid.NewGuid(), Date = new DateOnly(2026, 1, 10), PartyId = customer.Id, Total = 500 };
        db.Add(doc); await db.SaveChangesAsync();
        await migrator.MigrateAsync();
        db.ChangeTracker.Clear();
        check((await db.Documents.AsNoTracking().SingleAsync(x => x.Id == doc.Id)).Total == 500 && !await db.Set<OrderHeader>().AnyAsync(), "existing documents survive the upgrade");
        check((await db.Set<OrderSettings>().AsNoTracking().SingleAsync()).OverDeliveryTolerancePercent == 0, "the settings row is seeded with 0% tolerance");
        await migrator.MigrateAsync(Previous);
        check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'Orders'").SingleAsync() == 0, "downgrade without orders is allowed");
        await migrator.MigrateAsync();
        db.Add(new Quotation { Number = "QTN-LEG-1", RequestKey = Guid.NewGuid(), Date = new DateOnly(2026, 1, 11), ValidUntil = new DateOnly(2026, 1, 20), PartyId = customer.Id });
        await db.SaveChangesAsync();
        var refused = false;
        try { await migrator.MigrateAsync(Previous); }
        catch (Microsoft.Data.SqlClient.SqlException e) when (e.Number == 51071) { refused = true; }
        check(refused && await db.Set<Quotation>().AsNoTracking().AnyAsync(), "downgrade refused once orders exist");
    }
}
