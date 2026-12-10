using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Returns;

namespace PlasticFactoryManagement.Tests.Returns;

// TASK-055: sales returns (credit notes) and purchase returns (debit notes).
public static class ReturnTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        await Isolated(provider, connection, "Returns", (db, sp) => Operational(db, sp, (ok, name) => check(ok, "Returns: " + name), (a, name) => reject(a, "Returns: " + name)));
        await Isolated(provider, connection, "ReturnsGl", (db, sp) => Ledger(db, sp, (ok, name) => check(ok, "Returns GL: " + name), (a, name) => reject(a, "Returns GL: " + name)));
        await Isolated(provider, connection, "ReturnsRace", (db, sp) => Concurrency(db, provider, (ok, name) => check(ok, "Returns concurrency: " + name)));
        await Isolated(provider, connection, "ReturnsMigration", (db, sp) => Migration(db, sp, (ok, name) => check(ok, "Returns migration: " + name)), migrate: false);
    }

    private const string Previous = "20261208194548_CommercialTermsDiscountsCreditPriceLists";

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

    private static async Task Reconciled(ApplicationDbContext db, Action<bool, string> check, string stage)
    {
        db.ChangeTracker.Clear();
        var bad = await db.Batches.AsNoTracking()
            .Select(b => new { b.Number, b.AvailableKg, b.RemainingCost, b.OriginalKg, Kg = db.Set<InventoryTransaction>().Where(t => t.BatchId == b.Id).Sum(t => t.Quantity), Cost = db.Set<InventoryTransaction>().Where(t => t.BatchId == b.Id).Sum(t => t.Cost) })
            .Where(x => x.AvailableKg != x.Kg || x.RemainingCost != x.Cost || x.AvailableKg < 0 || x.RemainingCost < 0 || x.AvailableKg > x.OriginalKg).Select(x => x.Number).ToListAsync();
        check(bad.Count == 0, $"cached batch balances reconcile with the movement ledger ({stage}) {string.Join(",", bad)}");
    }

    private static CreateReturnViewModel Form(int originalId, DateOnly date, params (int LineId, decimal Kg, ReturnCondition Condition)[] lines) => new()
    {
        OriginalDocumentId = originalId, Date = date, Reason = ReturnReason.QualityIssue, ReasonText = "اختبار",
        Lines = lines.Select(x => new ReturnLineInput { OriginalLineId = x.LineId, Quantity = x.Kg, Condition = x.Condition }).ToList()
    };

    private static async Task Operational(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 10, 1);
        var supplier = new Party { Name = "RT Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "RT Customer", Kind = PartyKind.Customer };
        var item = new Item { Code = "RT-1", Name = "RT flakes", Stage = MaterialStage.Crushed };
        var other = new Item { Code = "RT-2", Name = "RT mixed", Stage = MaterialStage.Mixed };
        db.AddRange(supplier, customer, item, other);
        await db.SaveChangesAsync();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var sales = sp.GetRequiredService<SalesService>();
        var salesReturns = sp.GetRequiredService<SalesReturnService>();
        var purchaseReturns = sp.GetRequiredService<PurchaseReturnService>();
        var read = sp.GetRequiredService<ReturnReadService>();
        var cancellations = sp.GetRequiredService<CancellationService>();
        async Task<int> Buy(Item i, decimal kg, decimal price, DateOnly when) =>
            await purchases.Create(new() { Date = when, SupplierId = supplier.Id, Lines = [new() { ItemId = i.Id, Quantity = kg, UnitPrice = price }] });
        async Task<InventoryBatch> BatchOf(int documentId) { db.ChangeTracker.Clear(); return await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == documentId); }
        async Task<InventoryBatch> Batch(int id) { db.ChangeTracker.Clear(); return await db.Batches.AsNoTracking().SingleAsync(x => x.Id == id); }
        async Task<MaterialDocument> Doc(int id) { db.ChangeTracker.Clear(); return await db.Documents.AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Allocations).SingleAsync(x => x.Id == id); }
        async Task<decimal> Balance(Party p) { db.ChangeTracker.Clear(); return await db.Set<LedgerEntry>().Where(x => x.PartyId == p.Id).SumAsync(x => x.Amount); }
        async Task<string> Version(int returnId) { db.ChangeTracker.Clear(); return Convert.ToBase64String((await db.Set<DocumentReturn>().AsNoTracking().SingleAsync(x => x.DocumentId == returnId)).Version); }

        var a = await BatchOf(await Buy(item, 100, 10, date));            // A: 100 kg / 1000
        var b = await BatchOf(await Buy(item, 100, 20, date.AddDays(1))); // B: 100 kg / 2000
        // FIFO sale of 150 kg @ 30: A 100 (1000) then B 50 (1000); revenue 4500.
        var saleId = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date.AddDays(2), Lines = [new() { ItemId = item.Id, Quantity = 150, UnitPrice = 30 }] });
        var sale = await Doc(saleId);
        var line = sale.Lines.Single();
        check(line.Allocations.Count == 2 && line.Allocations.Sum(x => x.Cost) == 2000, "fixture: FIFO sale across two batches");

        // ------------------------------------------------ partial good return reverses the LAST allocation first (LIFO)
        var r1Form = Form(saleId, date.AddDays(3), (line.Id, 30, ReturnCondition.Good));
        var r1 = await salesReturns.Create(r1Form);
        check(await salesReturns.Create(r1Form) == r1, "replay of the same return request returns the same document");
        var changed = Form(saleId, date.AddDays(3), (line.Id, 31, ReturnCondition.Good));
        changed.RequestKey = r1Form.RequestKey;
        await reject(() => salesReturns.Create(changed), "same request key with a different payload is rejected");
        var r1Doc = await Doc(r1);
        check(r1Doc.Kind == DocumentKind.SaleReturn && r1Doc.Number.StartsWith("SRT-") && r1Doc.Total == 900 && r1Doc.Lines.Single().UnitPrice == 30, "credit note at the original net price (30 kg × 30)");
        check((await Batch(b.Id)).AvailableKg == 80 && (await Batch(b.Id)).RemainingCost == 1600 && (await Batch(a.Id)).AvailableKg == 0, "good goods return to the original batch B (last allocation) at the saved unit cost");
        check(await Balance(customer) == 3600, "customer ledger gets a negative credit-note entry");
        var r1Alloc = await db.Set<ReturnAllocation>().AsNoTracking().SingleAsync(x => x.ReturnLine.DocumentLine.DocumentId == r1);
        check(r1Alloc.BatchId == b.Id && r1Alloc.Quantity == 30 && r1Alloc.Cost == 600, "return allocation evidence saved");

        // ------------------------------------------------ damaged return spans two allocations, adds no stock
        var r2 = await salesReturns.Create(Form(saleId, date.AddDays(4), (line.Id, 40, ReturnCondition.Damaged)));
        var r2Line = await db.Set<DocumentReturnLine>().AsNoTracking().Include(x => x.Allocations).SingleAsync(x => x.DocumentLine.DocumentId == r2);
        check(r2Line.Cost == 600 && r2Line.Allocations.Count == 2 && r2Line.Allocations.Single(x => x.BatchId == b.Id).Quantity == 20 && r2Line.Allocations.Single(x => x.BatchId == a.Id).Quantity == 20,
            "damaged return: B's remaining 20 kg (400) then A 20 kg (200)");
        check((await Batch(b.Id)).AvailableKg == 80 && (await Batch(a.Id)).AvailableKg == 0, "damaged goods do not enter stock");
        check(!await db.Set<InventoryTransaction>().AnyAsync(x => x.DocumentId == r2), "damaged return has no stock movement");

        // ------------------------------------------------ limits
        await reject(() => salesReturns.Create(Form(saleId, date.AddDays(4), (line.Id, 80.001m, ReturnCondition.Good))), "over-return beyond original minus already returned rejected");
        await reject(() => salesReturns.Create(Form(saleId, date.AddDays(1), (line.Id, 1, ReturnCondition.Good))), "return dated before the sale rejected");
        await reject(() => salesReturns.Create(Form(saleId, date.AddDays(4), (line.Id, 0, ReturnCondition.Good))), "return without quantities rejected");
        await reject(() => salesReturns.Create(new CreateReturnViewModel { OriginalDocumentId = saleId, Date = date.AddDays(4), ReasonText = " ", Lines = [new() { OriginalLineId = line.Id, Quantity = 1 }] }), "return without reason text rejected");
        await reject(() => purchaseReturns.Create(Form(saleId, date.AddDays(4), (line.Id, 1, ReturnCondition.Good))), "purchase return service refuses a sale");
        var r3 = await salesReturns.Create(Form(saleId, date.AddDays(5), (line.Id, 10, ReturnCondition.Good)));
        check((await Batch(a.Id)).AvailableKg == 10 && (await Batch(a.Id)).RemainingCost == 100, "third return continues into allocation A at A's unit cost");
        var summary = await read.ForOriginal(await Doc(saleId));
        check(summary.ReturnedByLine[line.Id] == 80 && summary.Returns.Count == 3 && summary.ReturnedValue == 2400 && summary.CanReturn, "original sale shows 80 kg returned in three returns");
        await reject(() => cancellations.Cancel(saleId, "خطأ"), "a sale with live returns cannot be cancelled");
        await Reconciled(db, check, "after sales returns");

        // ------------------------------------------------ COGS / profit and revenue reports subtract returns
        var reports = sp.GetRequiredService<ProfitabilityReportService>();
        static decimal? Total(ProfitabilityReportViewModel r, string label) => r.Totals.Single(x => x.Label == label).Value;
        var profit = await reports.Get(new ProfitabilityFilter { Section = "Material", From = date, To = date.AddDays(5) });
        check(Total(profit, "إيراد البيع") == 2100 && Total(profit, "تكلفة البضاعة المباعة") == 700 && Total(profit, "مجمل الربح") == 1400 && Total(profit, "بيع كجم") == 70,
            "profitability: revenue 4500−2400, COGS 2000−1300, net kg 70");
        check(Total(profit, "مرتجعات المبيعات") == 2400 && Total(profit, "منها تكلفة مرتجعات تالفة (خسارة)") == 600, "profitability shows returns and the damaged loss");
        var bySource = await reports.Get(new ProfitabilityFilter { Section = "Source", From = date, To = date.AddDays(5) });
        check(Total(bySource, "إيراد البيع") == 2100 && Total(bySource, "تكلفة البضاعة المباعة") == 700, "source attribution nets returns through batch evidence");
        var saleOnly = await reports.Get(new ProfitabilityFilter { Section = "Material", From = date.AddDays(2), To = date.AddDays(2) });
        check(Total(saleOnly, "إيراد البيع") == 4500, "returns are dated on the return date, not the sale date");
        var revenueReport = await sp.GetRequiredService<ReportService>().Get("Sale", date, date.AddDays(5), 1);
        check(revenueReport.SalesSummary!.Revenue == 4500 && revenueReport.SalesSummary.ReturnedRevenue == 2400 && revenueReport.SalesSummary.NetRevenue == 2100 && revenueReport.SalesSummary.NetCost == 700,
            "revenue report shows sales, returns and net");
        var returnsReport = await read.Report(DocumentKind.SaleReturn, date, date.AddDays(5), customer.Id, null, null, 1);
        check(returnsReport.OriginalValue == 4500 && returnsReport.ReturnedValue == 2400 && returnsReport.NetValue == 2100 && returnsReport.DamagedCost == 600 && returnsReport.Rows.Count == 3, "returns report by period and party");
        check((await read.Report(DocumentKind.SaleReturn, date, date.AddDays(5), null, null, ReturnReason.Other, 1)).Rows.Count == 0, "returns report filters by reason");

        // ------------------------------------------------ cancellation of a return
        await reject(() => salesReturns.Cancel(r3, "خطأ", "AAAAAAAAAAA="), "stale version rejected");
        await salesReturns.Cancel(r3, "خطأ إدخال", await Version(r3));
        check((await Batch(a.Id)).AvailableKg == 0 && (await Doc(r3)).Status == DocumentStatus.Cancelled && await Balance(customer) == 2400, "cancelled return reverses stock and ledger");
        check(await db.Set<InventoryTransaction>().CountAsync(x => x.DocumentId == r3) == 2 && await db.Set<LedgerEntry>().CountAsync(x => x.DocumentId == r3) == 2, "originals retained with reversing records");
        await reject(() => salesReturns.Cancel(r3, "مرة ثانية", "AAAAAAAAAAA="), "cancelled return cannot be cancelled again");
        check((await read.ForOriginal(await Doc(saleId))).ReturnedByLine[line.Id] == 70, "cancelled return frees its quantity");
        // Restored stock moved since R1 → R1 can no longer be cancelled.
        await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date.AddDays(6), Lines = [new() { ItemId = item.Id, Quantity = 10, UnitPrice = 30, Allocations = [new() { BatchId = b.Id, Quantity = 10 }] }] });
        await reject(async () => await salesReturns.Cancel(r1, "خطأ", await Version(r1)), "return cancellation blocked once the restored stock moved");
        await Reconciled(db, check, "after return cancellations");

        // ------------------------------------------------ return against a cancelled sale
        var cancelledSale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date.AddDays(6), Lines = [new() { ItemId = item.Id, Quantity = 5, UnitPrice = 30 }] });
        await cancellations.Cancel(cancelledSale, "خطأ");
        await reject(async () => await salesReturns.Create(Form(cancelledSale, date.AddDays(7), ((await Doc(cancelledSale)).Lines.Single().Id, 1, ReturnCondition.Good))), "return after the original was cancelled rejected");

        // ------------------------------------------------ refund: only from a credit balance, cash moves out
        var cash = await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.IsDefaultForCash);
        await sp.GetRequiredService<TreasuryService>().AddOpening(new OpeningBalanceViewModel { CashAccountId = cash.Id, Date = date, Amount = 100000 });
        var unpaidRefund = Form(saleId, date.AddDays(7), (line.Id, 5, ReturnCondition.Good));
        unpaidRefund.RefundAmount = 100;
        await reject(() => salesReturns.Create(unpaidRefund), "refund refused while the customer still owes more than the return");
        var paidCustomer = new Party { Name = "RT Paid customer", Kind = PartyKind.Customer };
        db.Add(paidCustomer); await db.SaveChangesAsync();
        var paidSale = await sales.Create(new CreateSaleViewModel { CustomerId = paidCustomer.Id, Date = date.AddDays(7), Paid = 300, PaymentMethod = PaymentMethod.Cash, Lines = [new() { ItemId = item.Id, Quantity = 10, UnitPrice = 30 }] });
        var paidLine = (await Doc(paidSale)).Lines.Single();
        var tooMuch = Form(paidSale, date.AddDays(8), (paidLine.Id, 5, ReturnCondition.Good));
        tooMuch.RefundAmount = 150.01m;
        await reject(() => salesReturns.Create(tooMuch), "refund above the return value rejected");
        db.ChangeTracker.Clear();
        var cashBefore = (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == cash.Id)).CurrentBalance;
        var refundForm = Form(paidSale, date.AddDays(8), (paidLine.Id, 5, ReturnCondition.Good));
        refundForm.RefundAmount = 150;
        var refunded = await salesReturns.Create(refundForm);
        db.ChangeTracker.Clear();
        var refundHeader = await db.Set<DocumentReturn>().AsNoTracking().Include(x => x.RefundTransaction).SingleAsync(x => x.DocumentId == refunded);
        check(refundHeader.RefundAmount == 150 && refundHeader.RefundTransaction!.Amount == -150 && refundHeader.RefundTransaction.Kind == CashTransactionKind.ReturnRefund
            && (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == cash.Id)).CurrentBalance == cashBefore - 150, "refund pays the customer from the treasury");
        check(await Balance(paidCustomer) == 0, "credit note and refund leave the paid customer at zero");
        await salesReturns.Cancel(refunded, "خطأ", await Version(refunded));
        db.ChangeTracker.Clear();
        check((await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == cash.Id)).CurrentBalance == cashBefore && await Balance(paidCustomer) == 0
            && await db.Set<CashTransaction>().AnyAsync(x => x.ReversalOfTransactionId == refundHeader.RefundTransactionId), "cancelling a refunded return reverses the cash movement");

        // ------------------------------------------------ purchase returns
        var cPurchaseId = await Buy(other, 100, 5, date);
        var c = await BatchOf(cPurchaseId);
        var cPurchase = await Doc(cPurchaseId);
        var cLine = cPurchase.Lines.Single();
        await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date.AddDays(1), Lines = [new() { ItemId = other.Id, Quantity = 70, UnitPrice = 9, Allocations = [new() { BatchId = c.Id, Quantity = 70 }] }] });
        var blocked = false;
        try { await purchaseReturns.Create(Form(cPurchase.Id, date.AddDays(2), (cLine.Id, 40, ReturnCondition.Good))); }
        catch (BusinessException e) { blocked = e.Message.Contains(c.Number) && e.Message.Contains("SAL-"); }
        check(blocked, "purchase return blocked when stock was consumed; message names the batch and where it moved");
        var supplierBefore = await Balance(supplier);
        var p1 = await purchaseReturns.Create(Form(cPurchase.Id, date.AddDays(2), (cLine.Id, 20, ReturnCondition.Good)));
        var p1Doc = await Doc(p1);
        check(p1Doc.Kind == DocumentKind.PurchaseReturn && p1Doc.Number.StartsWith("PRT-") && p1Doc.Total == 100 && (await Batch(c.Id)).AvailableKg == 10 && (await Batch(c.Id)).RemainingCost == 50,
            "purchase return takes goods out of the batch at its cost");
        check(await Balance(supplier) == supplierBefore - 100, "supplier ledger gets a negative debit-note entry");
        await purchaseReturns.Create(Form(cPurchase.Id, date.AddDays(2), (cLine.Id, 10, ReturnCondition.Good)));
        check((await Batch(c.Id)).AvailableKg == 0 && (await Batch(c.Id)).RemainingCost == 0, "multiple purchase returns empty the batch exactly");
        await reject(() => purchaseReturns.Create(Form(cPurchase.Id, date.AddDays(2), (cLine.Id, 1, ReturnCondition.Good))), "purchase over-return beyond batch stock rejected");
        await reject(() => purchaseReturns.Create(Form(cPurchase.Id, date.AddDays(2), (cLine.Id, 1, ReturnCondition.Damaged))), "purchase return refuses the damaged condition");

        // Rollback: second line fails after the first line already moved stock → nothing is saved.
        var twoLines = await purchases.Create(new() { Date = date, SupplierId = supplier.Id, Lines = [new() { ItemId = other.Id, Quantity = 50, UnitPrice = 4 }, new() { ItemId = other.Id, Quantity = 50, UnitPrice = 6 }] });
        var twoDoc = await Doc(twoLines);
        var secondBatch = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLineId == twoDoc.Lines[1].Id);
        await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date, Lines = [new() { ItemId = other.Id, Quantity = 45, UnitPrice = 9, Allocations = [new() { BatchId = secondBatch.Id, Quantity = 45 }] }] });
        var prtBefore = await db.Documents.CountAsync(x => x.Kind == DocumentKind.PurchaseReturn);
        var failing = Form(twoLines, date.AddDays(1), (twoDoc.Lines[0].Id, 20, ReturnCondition.Good), (twoDoc.Lines[1].Id, 10, ReturnCondition.Good));
        await reject(() => purchaseReturns.Create(failing), "multi-line purchase return with one blocked line rejected");
        db.ChangeTracker.Clear();
        check(await db.Documents.CountAsync(x => x.Kind == DocumentKind.PurchaseReturn) == prtBefore && (await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLineId == twoDoc.Lines[0].Id)).AvailableKg == 50
            && !await db.Set<FinancialRequest>().AnyAsync(x => x.RequestKey == failing.RequestKey), "failed return rolls back every line and the request key");

        // Supplier refund (money in) and cancellation.
        var paidSupplier = new Party { Name = "RT Paid supplier", Kind = PartyKind.Supplier };
        db.Add(paidSupplier); await db.SaveChangesAsync();
        var paidPurchase = await purchases.Create(new() { Date = date, SupplierId = paidSupplier.Id, Paid = 1000, Lines = [new() { ItemId = other.Id, Quantity = 100, UnitPrice = 10 }] });
        var paidPurchaseLine = (await Doc(paidPurchase)).Lines.Single();
        db.ChangeTracker.Clear();
        var cashBeforeSupplier = (await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == cash.Id)).CurrentBalance;
        var supplierRefund = Form(paidPurchase, date.AddDays(1), (paidPurchaseLine.Id, 50, ReturnCondition.Good));
        supplierRefund.RefundAmount = 500;
        var p3 = await purchaseReturns.Create(supplierRefund);
        db.ChangeTracker.Clear();
        check((await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == cash.Id)).CurrentBalance == cashBeforeSupplier + 500, "supplier refund is received into the treasury");
        await reject(() => cancellations.Cancel(paidPurchase, "خطأ"), "a purchase with a live return cannot be cancelled");
        await purchaseReturns.Cancel(p3, "خطأ", await Version(p3));
        db.ChangeTracker.Clear();
        check((await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.Id == cash.Id)).CurrentBalance == cashBeforeSupplier
            && (await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLineId == paidPurchaseLine.Id)).AvailableKg == 100, "purchase return cancellation restores stock and reverses the refund");
        await cancellations.Cancel(paidPurchase, "خطأ بعد إلغاء المرتجع");
        check((await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLineId == paidPurchaseLine.Id)).AvailableKg == 0, "purchase can be cancelled once its return was cancelled");
        await Reconciled(db, check, "after purchase returns");

        // ------------------------------------------------ cross-month: sale in one month, return in the next
        var octSale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = new DateOnly(2026, 10, 30), Lines = [new() { ItemId = item.Id, Quantity = 20, UnitPrice = 40, Allocations = [new() { BatchId = b.Id, Quantity = 20 }] }] });
        var octLine = (await Doc(octSale)).Lines.Single();
        await salesReturns.Create(Form(octSale, new DateOnly(2026, 11, 2), (octLine.Id, 5, ReturnCondition.Good)));
        var october = await reports.Get(new ProfitabilityFilter { Section = "Material", ItemId = item.Id, From = new DateOnly(2026, 10, 30), To = new DateOnly(2026, 10, 31) });
        var november = await reports.Get(new ProfitabilityFilter { Section = "Material", ItemId = item.Id, From = new DateOnly(2026, 11, 1), To = new DateOnly(2026, 11, 30) });
        check(Total(october, "إيراد البيع") == 800 && Total(november, "إيراد البيع") == -200 && Total(november, "تكلفة البضاعة المباعة") == -100,
            "cross-month: the October sale stays in October, the November return reduces November");
        await Reconciled(db, check, "after the cross-month return");
    }

    // GL: every return entry balances and every reconciliation check stays at zero, including after cancellation.
    private static async Task Ledger(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var activation = BusinessClock.Today.AddDays(-20);
        var cash = await db.Set<CashAccount>().AsNoTracking().SingleAsync(x => x.IsDefaultForCash);
        await sp.GetRequiredService<TreasuryService>().AddOpening(new OpeningBalanceViewModel { CashAccountId = cash.Id, Date = activation.AddDays(-1), Amount = 100000 });
        await sp.GetRequiredService<AccountingService>().Activate(new ActivationViewModel { Date = activation, Confirm = true });
        var supplier = new Party { Name = "RG Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "RG Customer", Kind = PartyKind.Customer };
        var item = new Item { Code = "RG-1", Name = "RG pellets", Stage = MaterialStage.Granulated };
        db.AddRange(supplier, customer, item);
        await db.SaveChangesAsync();
        var purchaseId = await sp.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = activation.AddDays(1), Paid = 900, PaymentMethod = PaymentMethod.Cash,
            Lines = [new() { ItemId = item.Id, Quantity = 300, UnitPrice = 3.333m }] });
        var saleId = await sp.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = activation.AddDays(2), DocumentDiscountAmount = 12.34m, Paid = 900, PaymentMethod = PaymentMethod.Cash,
            Lines = [new() { ItemId = item.Id, Quantity = 100, UnitPrice = 9.99m, DiscountPercent = 7.5m }] });
        var s = await db.Set<AccountingSettings>().AsNoTracking().SingleAsync();
        async Task<decimal> Gl(int account) => await db.Set<JournalLine>().Where(x => x.AccountId == account).SumAsync(x => x.Debit - x.Credit);
        async Task Reconciled(string stage)
        {
            db.ChangeTracker.Clear();
            var integrity = await sp.GetRequiredService<AccountingService>().Integrity();
            foreach (var c in integrity.Checks) check(c.Difference == 0, $"reconciliation ({stage}): {c.Name}");
            check(integrity.UnbalancedEntries.Count == 0, $"balanced entries ({stage})");
            var consistency = await sp.GetRequiredService<FinancialReportService>().Consistency(new StatementFilter { From = activation, To = BusinessClock.Today });
            check(consistency.Residual == 0, $"gross-profit consistency residual is zero with discounted sales and returns ({stage}): {consistency.Residual}");
        }
        await Reconciled("before returns");
        db.ChangeTracker.Clear();
        var saleLine = (await db.Documents.AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == saleId)).Lines.Single();
        var purchaseLine = (await db.Documents.AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == purchaseId)).Lines.Single();
        var returns = sp.GetRequiredService<SalesReturnService>();
        var good = await returns.Create(Form(saleId, activation.AddDays(3), (saleLine.Id, 33.333m, ReturnCondition.Good)));
        var damaged = Form(saleId, activation.AddDays(4), (saleLine.Id, 66.667m, ReturnCondition.Damaged));
        damaged.RefundAmount = 50;
        var full = await returns.Create(damaged);
        db.ChangeTracker.Clear();
        var credited = await db.Documents.Where(x => x.Id == good || x.Id == full).SumAsync(x => x.Total);
        check(credited == saleLine.Total, "a fully returned line credits exactly its net total (residual on the last return)");
        check(await Gl(s.SalesReturnsAccountId) == credited, "Dr sales returns at the credited net value");
        var damagedCost = await db.Set<DocumentReturnLine>().Where(x => x.DocumentLine.DocumentId == full).SumAsync(x => x.Cost);
        check(await Gl(s.InventoryLossAccountId) == damagedCost && damagedCost > 0, "damaged goods: Dr inventory loss / Cr COGS");
        check(await Gl(s.CogsAccountId) == 0, "COGS fully reversed after the whole sale was returned");
        await Reconciled("after sales returns");
        var purchaseReturn = Form(purchaseId, activation.AddDays(5), (purchaseLine.Id, 100.001m, ReturnCondition.Good));
        purchaseReturn.RefundAmount = 0;
        var prt = await sp.GetRequiredService<PurchaseReturnService>().Create(purchaseReturn);
        await Reconciled("after purchase return");
        string Version(int id) { db.ChangeTracker.Clear(); return Convert.ToBase64String(db.Set<DocumentReturn>().AsNoTracking().Single(x => x.DocumentId == id).Version); }
        await sp.GetRequiredService<PurchaseReturnService>().Cancel(prt, "اختبار", Version(prt));
        await returns.Cancel(full, "اختبار", Version(full));
        await Reconciled("after return cancellations");
        check(await Gl(s.InventoryLossAccountId) == 0 && await Gl(s.PurchaseReturnsAccountId) == 0, "cancellation reverses the return entries");
        db.ChangeTracker.Clear();
        check(await db.Set<JournalEntry>().CountAsync(x => x.SourceType == JournalSourceType.Reversal && (x.OriginalSourceType == JournalSourceType.SalesReturn || x.OriginalSourceType == JournalSourceType.PurchaseReturn)) == 2,
            "one reversing entry per cancelled return");
    }

    // A return and a sale racing for the same batch: the posting lock serializes them and stock never goes negative.
    private static async Task Concurrency(ApplicationDbContext db, IServiceProvider provider, Action<bool, string> check)
    {
        var date = new DateOnly(2026, 10, 1);
        var supplier = new Party { Name = "RC Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "RC Customer", Kind = PartyKind.Customer };
        var item = new Item { Code = "RC-1", Name = "RC flakes", Stage = MaterialStage.Crushed };
        db.AddRange(supplier, customer, item);
        await db.SaveChangesAsync();
        using (var setup = provider.CreateScope())
        {
            setup.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            await setup.ServiceProvider.GetRequiredService<PurchaseService>().Create(new() { Date = date, SupplierId = supplier.Id, Lines = [new() { ItemId = item.Id, Quantity = 100, UnitPrice = 5 }] });
        }
        var batch = await db.Batches.AsNoTracking().Include(x => x.DocumentLine).SingleAsync(x => x.ItemId == item.Id);
        async Task<bool> Compete(Func<IServiceProvider, Task> action)
        {
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.SetConnectionString(db.Database.GetConnectionString());
            try { await action(scope.ServiceProvider); return true; } catch (BusinessException) { return false; }
        }
        var results = await Task.WhenAll(
            Compete(sp => sp.GetRequiredService<PurchaseReturnService>().Create(Form(batch.DocumentLine.DocumentId, date.AddDays(1), (batch.DocumentLineId, 80, ReturnCondition.Good)))),
            Compete(sp => sp.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date.AddDays(1), Lines = [new() { ItemId = item.Id, Quantity = 80, UnitPrice = 9, Allocations = [new() { BatchId = batch.Id, Quantity = 80 }] }] })));
        db.ChangeTracker.Clear();
        var after = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == batch.Id);
        check(results.Count(x => x) == 1 && after.AvailableKg == 20, "exactly one of a concurrent return and sale of the same batch wins");
        await Reconciled(db, check, "after the race");
    }

    // A populated TASK-054 database upgrades unchanged; downgrade is allowed without returns and refused with them.
    private static async Task Migration(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check)
    {
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(Previous);
        var customer = new Party { Name = "Legacy return customer", Kind = PartyKind.Customer };
        db.Add(customer); await db.SaveChangesAsync();
        var doc = new MaterialDocument { Kind = DocumentKind.Sale, Status = DocumentStatus.Finalized, Number = "SAL-LEG-R", RequestKey = Guid.NewGuid(), Date = new DateOnly(2026, 1, 10), PartyId = customer.Id, Total = 500 };
        db.Add(doc); await db.SaveChangesAsync();
        await migrator.MigrateAsync();
        db.ChangeTracker.Clear();
        check((await db.Documents.AsNoTracking().SingleAsync(x => x.Id == doc.Id)).Total == 500 && !await db.Set<DocumentReturn>().AnyAsync(), "existing documents survive the upgrade");
        await migrator.MigrateAsync(Previous);
        check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'DocumentReturn'").SingleAsync() == 0, "downgrade without returns is allowed");
        await migrator.MigrateAsync();
        var returnDoc = new MaterialDocument { Kind = DocumentKind.SaleReturn, Status = DocumentStatus.Finalized, Number = "SRT-LEG-1", RequestKey = Guid.NewGuid(), Date = new DateOnly(2026, 1, 11), PartyId = customer.Id, Total = 10 };
        db.Add(returnDoc); await db.SaveChangesAsync();
        db.Add(new DocumentReturn { DocumentId = returnDoc.Id, OriginalDocumentId = doc.Id, Reason = ReturnReason.Other, ReasonText = "keep" }); await db.SaveChangesAsync();
        var refused = false;
        try { await migrator.MigrateAsync(Previous); }
        catch (Microsoft.Data.SqlClient.SqlException e) when (e.Number == 51080) { refused = true; }
        check(refused && await db.Set<DocumentReturn>().AsNoTracking().AnyAsync(), "downgrade refused once returns exist");
    }
}
