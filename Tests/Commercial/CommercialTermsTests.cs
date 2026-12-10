using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using static PlasticFactoryManagement.Services.CommercialService;

namespace PlasticFactoryManagement.Tests.Commercial;

// TASK-054: discounts, payment terms, aging, credit limits, price lists, GL treatment, migration and authorization.
public static class CommercialTermsTests
{
    private const string Previous = "20261208193600_StockCountsAdjustmentsAndReorderAlerts";

    public static async Task RunIsolated(IServiceProvider provider, string connection, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        Calculation((ok, name) => check(ok, "Commercial calc: " + name));
        await RejectsCalculation((a, name) => reject(a, "Commercial calc: " + name));
        Authorization((ok, name) => check(ok, "Commercial auth: " + name));
        await Isolated(provider, connection, "Commercial", (db, sp) => Operational(db, sp, (ok, name) => check(ok, "Commercial: " + name), (a, name) => reject(a, "Commercial: " + name)));
        await Isolated(provider, connection, "CommercialGl", (db, sp) => Ledger(db, sp, (ok, name) => check(ok, "Commercial GL: " + name), (a, name) => reject(a, "Commercial GL: " + name)));
        await Isolated(provider, connection, "CommercialMigration", (db, sp) => Migration(db, sp, (ok, name) => check(ok, "Commercial migration: " + name)), migrate: false);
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

    private static void Calculation(Action<bool, string> check)
    {
        // 3 kg × 3.335 = 10.005 → 10.01 (away from zero); 12.5% of 10.01 = 1.25125 → 1.25.
        var p = Calculate([new(3, 3.335m, 12.5m, 0), new(2, 5, null, 1.5m), new(1, 4, null, 0)], 2.03m, 100, 100);
        check(p.Lines[0].Gross == 10.01m && p.Lines[0].Discount == 1.25m && p.Lines[1].Discount == 1.5m && p.Lines[2].Discount == 0, "line gross and line discounts round to 2 places");
        check(p.Lines.Sum(x => x.Share) == 2.03m && p.DocumentDiscount == 2.03m && p.Lines.All(x => x.Share >= 0 && x.Net >= 0), "header discount distributes exactly with no negative line");
        check(p.Gross == 24.01m && p.DiscountTotal == 4.78m && p.Net == 19.23m && p.Lines.Sum(x => x.Net) == p.Net, "net = gross − line discounts − header discount");
        // Header shares follow the value after line discounts: 8.76 / 8.5 / 4 of 21.26.
        check(p.Lines[0].Share == 0.84m && p.Lines[1].Share == 0.81m && p.Lines[2].Share == 0.38m, "proportional shares by largest remainder");
        var tiny = Calculate([new(1, 0.03m, null, 0), new(1, 0.03m, null, 0), new(1, 0.03m, null, 0)], 0.05m, 100, 100);
        check(tiny.Lines.Sum(x => x.Share) == 0.05m && tiny.Lines.All(x => x.Net >= 0) && tiny.Net == 0.04m, "piastre residuals never push a small line below zero");
        var full = Calculate([new(1, 10, 100m, 0)], 0, 100, 100);
        check(full.Net == 0 && full.DiscountTotal == 10, "100% discount allowed when the limit is 100");
    }

    private static async Task RejectsCalculation(Func<Func<Task>, string, Task> reject)
    {
        await reject(() => Task.Run(() => Calculate([new(1, 10, 5, 1)], 0, 100, 100)), "percent and amount together rejected");
        await reject(() => Task.Run(() => Calculate([new(1, 10, 11, 0)], 0, 10, 100)), "line discount above the line limit rejected");
        await reject(() => Task.Run(() => Calculate([new(1, 10, 5, 0), new(1, 10, 5, 0)], 1.5m, 100, 10)), "document discount above the document limit rejected");
        await reject(() => Task.Run(() => Calculate([new(1, 10, null, 0)], 10.01m, 100, 100)), "header discount above the line values rejected");
        await reject(() => Task.Run(() => Calculate([new(1, 10, null, 0.001m)], 0, 100, 100)), "discount amount with 3 places rejected");
    }

    private static void Authorization(Action<bool, string> check)
    {
        foreach (var type in new[] { typeof(Controllers.CommercialTermsController), typeof(Controllers.PriceListsController) })
            check(type.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Any(x => x.Policy == "Finance")
                && !type.GetMethods().Any(m => m.GetCustomAttributes(typeof(AllowAnonymousAttribute), true).Length > 0),
                type.Name + " is Admin/Owner only (Employee never sees prices, balances or costs)");
    }

    private static async Task Operational(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var date = new DateOnly(2026, 6, 1);
        var supplier = new Party { Name = "CT Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "CT Customer", Kind = PartyKind.Customer };
        var other = new Party { Name = "CT Other", Kind = PartyKind.Customer };
        var item = new Item { Code = "CT-1", Name = "CT flakes", Stage = MaterialStage.Crushed };
        db.AddRange(supplier, customer, other, item);
        await db.SaveChangesAsync();
        var purchases = sp.GetRequiredService<PurchaseService>();
        var sales = sp.GetRequiredService<SalesService>();
        var commercial = sp.GetRequiredService<CommercialService>();
        var lists = sp.GetRequiredService<PriceListService>();
        var aging = sp.GetRequiredService<AgingService>();
        var ledger = sp.GetRequiredService<LedgerService>();
        var terms = await db.Set<PaymentTerm>().AsNoTracking().ToDictionaryAsync(x => x.DaysNet);
        check(terms.Keys.OrderBy(x => x).SequenceEqual(new[] { 0, 7, 15, 30, 60 }) && terms[0].Name == "نقدي", "payment terms seeded (cash, 7, 15, 30, 60)");
        check((await commercial.Settings()).MaxLineDiscountPercent == 100, "settings row seeded");

        // ---------------------------------------------------- purchase discount → batch cost
        var purchaseId = await purchases.Create(new CreatePurchaseViewModel
        {
            SupplierId = supplier.Id, Date = date, PaymentTermId = terms[30].Id, DocumentDiscountAmount = 100,
            Lines = [new() { ItemId = item.Id, Quantity = 1000, UnitPrice = 10, DiscountPercent = 10 }, new() { ItemId = item.Id, Quantity = 500, UnitPrice = 8 }]
        });
        db.ChangeTracker.Clear();
        var purchase = await db.Documents.AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == purchaseId);
        var pHeader = await db.Set<DocumentCommercialTerms>().AsNoTracking().SingleAsync(x => x.DocumentId == purchaseId);
        var batches = await db.Batches.AsNoTracking().Where(x => x.DocumentLine.DocumentId == purchaseId).OrderBy(x => x.Id).ToListAsync();
        // Gross 10000 + 4000; line discount 1000; header 100 over 9000/4000 → 69.23 / 30.77.
        check(pHeader.GrossTotal == 14000 && pHeader.LineDiscountTotal == 1000 && pHeader.DocumentDiscountAmount == 100 && purchase.Total == 12900, "purchase stores gross, discount and NET total");
        check(batches.Select(x => x.OriginalCost).SequenceEqual(new[] { 8930.77m, 3969.23m }) && batches.Sum(x => x.OriginalCost) == purchase.Total, "purchase discount reduces batch cost (net unit cost)");
        check(await db.Set<LedgerEntry>().Where(x => x.DocumentId == purchaseId).SumAsync(x => x.Amount) == 12900, "supplier ledger uses the NET total");
        check(pHeader.DueDate == date.AddDays(30) && pHeader.DaysNet == 30, "purchase due date = date + 30");

        // ---------------------------------------------------- price lists: tiers, validity, party list, default
        var defaultList = await lists.Save(new EditPriceListViewModel { Name = "بيع عام", Kind = PriceListKind.Sales, IsDefault = true,
            Rows = [new() { ItemId = item.Id, PricePerKg = 20, MinQuantityKg = 0 }, new() { ItemId = item.Id, PricePerKg = 18, MinQuantityKg = 100 }, new() { ItemId = item.Id, PricePerKg = 16, MinQuantityKg = 500 }] });
        var vipList = await lists.Save(new EditPriceListViewModel { Name = "بيع كبار العملاء", Kind = PriceListKind.Sales, ValidFrom = date, ValidTo = date.AddDays(10),
            Rows = [new() { ItemId = item.Id, PricePerKg = 15, MinQuantityKg = 0 }] });
        await lists.SavePartyTerms(new EditPartyTermsViewModel { PartyId = customer.Id, PriceListId = vipList, DefaultPaymentTermId = terms[15].Id });
        check((await commercial.PriceFor(PriceListKind.Sales, other.Id, item.Id, 50, date))!.PricePerKg == 20, "tier: quantity under the first break uses the base price");
        check((await commercial.PriceFor(PriceListKind.Sales, other.Id, item.Id, 100, date))!.PricePerKg == 18 && (await commercial.PriceFor(PriceListKind.Sales, other.Id, item.Id, 499.999m, date))!.PricePerKg == 18, "tier: highest break not above the quantity applies");
        check((await commercial.PriceFor(PriceListKind.Sales, other.Id, item.Id, 750, date))!.PricePerKg == 16, "tier: top break");
        check((await commercial.PriceFor(PriceListKind.Sales, customer.Id, item.Id, 750, date.AddDays(5)))!.PricePerKg == 15, "party list wins while valid");
        check((await commercial.PriceFor(PriceListKind.Sales, customer.Id, item.Id, 750, date.AddDays(11)))!.PricePerKg == 16, "expired party list falls back to the default list");
        check((await commercial.PriceFor(PriceListKind.Sales, customer.Id, item.Id, 750, date.AddDays(-1)))!.PricePerKg == 16, "party list not yet valid falls back to the default list");
        check(await commercial.PriceFor(PriceListKind.Purchase, supplier.Id, item.Id, 750, date) == null, "no purchase list → no quote");
        await reject(() => lists.Save(new EditPriceListViewModel { Name = "بيع ثاني", Kind = PriceListKind.Sales, ValidFrom = date, ValidTo = date.AddDays(-1) }), "validity end before start rejected");
        await reject(() => lists.Save(new EditPriceListViewModel { Name = "مكرر", Kind = PriceListKind.Sales, Rows = [new() { ItemId = item.Id, PricePerKg = 1 }, new() { ItemId = item.Id, PricePerKg = 2 }] }), "duplicate tier rejected");
        await reject(() => lists.SavePartyTerms(new EditPartyTermsViewModel { PartyId = supplier.Id, CreditLimit = 100 }), "credit limit on a supplier rejected");

        // ---------------------------------------------------- sale with discounts, list price source, due date
        var saleDate = date.AddDays(5);
        var saleId = await sales.Create(new CreateSaleViewModel
        {
            CustomerId = customer.Id, Date = saleDate, DocumentDiscountAmount = 50, Paid = 300,
            Lines = [new() { ItemId = item.Id, Quantity = 100, UnitPrice = 15, DiscountAmount = 100 }, new() { ItemId = item.Id, Quantity = 50, UnitPrice = 17.5m }]
        });
        db.ChangeTracker.Clear();
        var sale = await db.Documents.AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Allocations).SingleAsync(x => x.Id == saleId);
        var sHeader = await db.Set<DocumentCommercialTerms>().AsNoTracking().SingleAsync(x => x.DocumentId == saleId);
        var sLines = await db.Set<DocumentLineCommercial>().AsNoTracking().Where(x => x.DocumentLine.DocumentId == saleId).OrderBy(x => x.DocumentLineId).ToListAsync();
        check(sHeader.GrossTotal == 2375 && sHeader.DiscountTotal == 150 && sale.Total == 2225 && sale.Lines.Sum(x => x.Total) == 2225, "sale gross 2375, discount 150, net 2225");
        check(await db.Set<LedgerEntry>().Where(x => x.DocumentId == saleId && x.PaymentId == null).SumAsync(x => x.Amount) == 2225, "customer ledger uses the NET total");
        check(sHeader.PaymentTermId == terms[15].Id && sHeader.DueDate == saleDate.AddDays(15), "party default term applies and due date = date + 15");
        check(sLines[0].PriceSource == PriceSource.List && sLines[0].ListUnitPrice == 15 && sLines[0].PriceListItemId != null
            && sLines[1].PriceSource == PriceSource.Manual && sLines[1].ListUnitPrice == 15 && sLines[1].PriceListItemId == null, "price source List vs Manual with list price snapshot");
        var cogs = sale.Lines.SelectMany(x => x.Allocations).Sum(x => x.Cost);
        check(cogs == decimal.Round(150 * 8930.77m / 1000, 6, MidpointRounding.ToZero), "COGS uses the net purchase unit cost and ignores the sale discount");

        // Editing the list never changes posted documents.
        var vip = await db.Set<PriceList>().AsNoTracking().Include(x => x.Items).SingleAsync(x => x.Id == vipList);
        await lists.Save(new EditPriceListViewModel { Id = vipList, OriginalRowVersion = Convert.ToBase64String(vip.Version), Name = vip.Name, Kind = vip.Kind, IsActive = true, ValidFrom = vip.ValidFrom, ValidTo = vip.ValidTo,
            Rows = [new() { Id = vip.Items.Single().Id, ItemId = item.Id, PricePerKg = 14, MinQuantityKg = 0 }] });
        db.ChangeTracker.Clear();
        var oldItem = await db.Set<PriceListItem>().AsNoTracking().SingleAsync(x => x.Id == sLines[0].PriceListItemId);
        check(!oldItem.IsActive && oldItem.PricePerKg == 15 && (await db.Set<DocumentLineCommercial>().AsNoTracking().SingleAsync(x => x.Id == sLines[0].Id)).ListUnitPrice == 15
            && (await db.Documents.AsNoTracking().SingleAsync(x => x.Id == saleId)).Total == 2225, "editing a price keeps the old tier as history; posted lines unchanged");
        check((await commercial.PriceFor(PriceListKind.Sales, customer.Id, item.Id, 1, saleDate))!.PricePerKg == 14, "new price applies to new documents");
        var variance = await lists.Variance(date, date.AddDays(30), PriceListKind.Sales, true).ToListAsync();
        check(variance.Count == 1 && variance[0].Variance == 2.5m && variance[0].VarianceValue == 125, "price variance report lists the manual line vs its list price");

        // ---------------------------------------------------- profitability shows gross / discount / net
        var report = await sp.GetRequiredService<ProfitabilityReportService>().Get(new ProfitabilityFilter { Section = "Material", From = date, To = date.AddDays(30) });
        decimal? Total(string name) => report.Totals.Single(x => x.Label == name).Value;
        check(Total("إيراد البيع") == 2225 && Total("خصم مبيعات") == 150 && Total("إيراد قبل الخصم") == 2375 && Total("مجمل الربح") == 2225 - cogs, "profitability: revenue is net, discount and gross shown");

        // ---------------------------------------------------- aging with partial payments and FIFO on-account credit
        // Sale due saleDate+15 (2225, 300 paid at entry → 1925 open).
        var asOf = saleDate.AddDays(15 + 40);
        var row = (await aging.Report(PartyKind.Customer, asOf, customer.Id)).Single();
        check(row.Documents.Single().Open == 1925 && row.Buckets[2] == 1925 && row.Overdue == 1925, "partial payment: open 1925 lands in the 31-60 bucket");
        await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = saleDate.AddDays(20), Amount = 425, Method = PaymentMethod.Cash });
        row = (await aging.Report(PartyKind.Customer, asOf, customer.Id)).Single();
        check(row.Documents.Single().SuggestedCredit == 425 && row.Documents.Single().Open == 1500 && row.Balance == 1500 && row.Buckets[2] == 1500, "unlinked payment applied FIFO as a suggestion");
        check(await db.Set<LedgerEntry>().CountAsync(x => x.PartyId == customer.Id) == 3, "aging never writes to the ledger");
        check(AgingService.BucketOf(0) == 0 && AgingService.BucketOf(1) == 1 && AgingService.BucketOf(30) == 1 && AgingService.BucketOf(31) == 2 && AgingService.BucketOf(60) == 2
            && AgingService.BucketOf(61) == 3 && AgingService.BucketOf(90) == 3 && AgingService.BucketOf(91) == 4, "bucket boundaries 0 / 1-30 / 31-60 / 61-90 / 90+");
        check((await aging.Report(PartyKind.Customer, saleDate.AddDays(15), customer.Id)).Single().Buckets[0] == 1925, "on the due date the invoice is current");
        var supplierRow = (await aging.Report(PartyKind.Supplier, date.AddDays(31), supplier.Id)).Single();
        check(supplierRow.Buckets[1] == 12900 && supplierRow.Overdue == 12900, "supplier aging: payable one day overdue");

        // ---------------------------------------------------- credit limit and overdue rule
        await lists.SavePartyTerms(new EditPartyTermsViewModel { PartyId = customer.Id, PriceListId = vipList, DefaultPaymentTermId = terms[15].Id, CreditLimit = 2000, MaxOverdueDays = 60 });
        var creditDate = saleDate.AddDays(21); // after the 425 payment; invoice 6 days overdue (allowed: 60)
        CreateSaleViewModel Over(string reason = "") => new() { CustomerId = customer.Id, Date = creditDate, CreditOverrideReason = reason, Lines = [new() { ItemId = item.Id, Quantity = 50, UnitPrice = 14 }] };
        var status = await commercial.Credit(customer.Id, creditDate);
        check(status.Limit == 2000 && status.Used == 1500 && status.Available == 500 && status.Overdue == 1500 && status.OldestOverdueDays == 6, "customer card: limit, used, available, overdue");
        await reject(() => sales.Create(Over()), "sale beyond the credit limit blocked without override");
        var within = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = creditDate, Paid = 300, Lines = [new() { ItemId = item.Id, Quantity = 50, UnitPrice = 14 }] });
        check(within > 0, "sale within the limit (unpaid part counts, not the gross) is allowed");
        var overridden = await sales.Create(Over("عميل قديم وموافقة المالك"));
        var oHeader = await db.Set<DocumentCommercialTerms>().AsNoTracking().SingleAsync(x => x.DocumentId == overridden);
        check(oHeader.CreditOverrideReason == "عميل قديم وموافقة المالك" && oHeader.CreditOverrideBy.Length > 0, "override reason and user stored on the document");
        await lists.SavePartyTerms(new EditPartyTermsViewModel { PartyId = customer.Id, DefaultPaymentTermId = terms[15].Id, MaxOverdueDays = 10 });
        await reject(() => sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = saleDate.AddDays(15 + 11), Paid = 140, Lines = [new() { ItemId = item.Id, Quantity = 10, UnitPrice = 14 }] }),
            "invoice overdue more than MaxOverdueDays blocks even a fully paid sale");
        var lateOk = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = saleDate.AddDays(15 + 10), Paid = 140, Lines = [new() { ItemId = item.Id, Quantity = 10, UnitPrice = 14 }] });
        check(lateOk > 0, "overdue exactly MaxOverdueDays is allowed");

        // ---------------------------------------------------- replay / legacy fingerprint
        var key = Guid.NewGuid();
        var plain = new CreateSaleViewModel { RequestKey = key, CustomerId = other.Id, Date = creditDate, Lines = [new() { ItemId = item.Id, Quantity = 1, UnitPrice = 20 }] };
        var first = await sales.Create(plain);
        check(await sales.Create(plain) == first, "sale without terms replays the same document");
        var legacyHash = RequestFingerprint.Hash(new { plain.Date, plain.CustomerId, plain.Notes, plain.Paid, plain.PaymentMethod, Lines = new[] { new { ItemId = item.Id, Quantity = 1m, UnitPrice = 20m, Allocations = new List<BatchAllocationViewModel>() } } });
        check((await db.Set<FinancialRequest>().AsNoTracking().SingleAsync(x => x.RequestKey == key)).PayloadHash == legacyHash, "a sale without commercial fields keeps the pre-TASK-054 fingerprint");
        plain.DocumentDiscountAmount = 1;
        await reject(() => sales.Create(plain), "same request key with a discount added is rejected");
        check((await db.Set<DocumentCommercialTerms>().AsNoTracking().SingleAsync(x => x.DocumentId == first)).DueDate == creditDate, "no term and no party default → cash, due on the document date");

        // Max discount settings enforced at posting.
        await lists.SaveSettings(new CommercialSettingsViewModel { MaxLineDiscountPercent = 5, MaxDocumentDiscountPercent = 8 });
        await reject(() => sales.Create(new CreateSaleViewModel { CustomerId = other.Id, Date = creditDate, Lines = [new() { ItemId = item.Id, Quantity = 1, UnitPrice = 20, DiscountPercent = 6 }] }), "posting rejects a line discount above the setting");
        await reject(() => sales.Create(new CreateSaleViewModel { CustomerId = other.Id, Date = creditDate, DocumentDiscountAmount = 1, Lines = [new() { ItemId = item.Id, Quantity = 1, UnitPrice = 20, DiscountPercent = 5 }] }), "posting rejects a document discount above the setting");
        await reject(() => purchases.Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = date, Lines = [new() { ItemId = item.Id, Quantity = 1, UnitPrice = 20, DiscountAmount = 2 }] }), "purchase discount above the setting rejected");

        // Cancelling a discounted sale reverses the NET amount in the ledger.
        await sp.GetRequiredService<CancellationService>().Cancel(overridden, "خطأ");
        check(await db.Set<LedgerEntry>().Where(x => x.DocumentId == overridden).SumAsync(x => x.Amount) == 0, "cancellation nets the customer ledger to zero");
        check(!(await aging.Report(PartyKind.Customer, creditDate, customer.Id)).Single().Documents.Any(x => x.DocumentId == overridden), "cancelled invoices leave the aging report");
    }

    // Gross method in the GL: revenue gross, discount in Sales discounts, receivables net; reconciliation stays at zero.
    private static async Task Ledger(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var activation = BusinessClock.Today.AddDays(-20);
        await sp.GetRequiredService<AccountingService>().Activate(new ActivationViewModel { Date = activation, Confirm = true });
        var supplier = new Party { Name = "CG Supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "CG Customer", Kind = PartyKind.Customer };
        var item = new Item { Code = "CG-1", Name = "CG pellets", Stage = MaterialStage.Other };
        db.AddRange(supplier, customer, item);
        await db.SaveChangesAsync();
        await sp.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel { SupplierId = supplier.Id, Date = activation.AddDays(1), DocumentDiscountAmount = 33.33m,
            Lines = [new() { ItemId = item.Id, Quantity = 300, UnitPrice = 3.333m, DiscountPercent = 2.5m }] });
        var saleId = await sp.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = activation.AddDays(2), DocumentDiscountAmount = 12.34m, Paid = 100,
            Lines = [new() { ItemId = item.Id, Quantity = 100, UnitPrice = 9.99m, DiscountPercent = 7.5m }] });
        var s = await db.Set<AccountingSettings>().AsNoTracking().SingleAsync();
        async Task<decimal> Gl(int account) => await db.Set<JournalLine>().Where(x => x.AccountId == account).SumAsync(x => x.Debit - x.Credit);
        var header = await db.Set<DocumentCommercialTerms>().AsNoTracking().SingleAsync(x => x.DocumentId == saleId);
        check(await Gl(s.SalesDiscountsAccountId) == header.DiscountTotal && await Gl(s.SalesRevenueAccountId) == -header.GrossTotal, "sale journal: revenue gross, discount in sales discounts");
        async Task Reconciled(string stage)
        {
            db.ChangeTracker.Clear();
            var integrity = await sp.GetRequiredService<AccountingService>().Integrity();
            foreach (var c in integrity.Checks) check(c.Difference == 0, $"reconciliation ({stage}): {c.Name}");
            check(integrity.UnbalancedEntries.Count == 0, $"balanced entries ({stage})");
        }
        await Reconciled("after discounted purchase and sale");
        await sp.GetRequiredService<CancellationService>().Cancel(saleId, "اختبار");
        check(await Gl(s.SalesDiscountsAccountId) == 0 && await Gl(s.SalesRevenueAccountId) == 0, "cancellation reverses revenue and discount");
        await Reconciled("after cancellation");
    }

    // A populated pre-TASK-054 database upgrades with totals unchanged; downgrade is safe without new data, refused with it.
    private static async Task Migration(ApplicationDbContext db, IServiceProvider sp, Action<bool, string> check)
    {
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(Previous);
        var customer = new Party { Name = "Legacy commercial customer", Kind = PartyKind.Customer };
        db.Add(customer); await db.SaveChangesAsync();
        var doc = new MaterialDocument { Kind = DocumentKind.Sale, Status = DocumentStatus.Finalized, Number = "SAL-LEG-1", RequestKey = Guid.NewGuid(), Date = new DateOnly(2026, 1, 10), PartyId = customer.Id, Total = 1234.56m };
        db.Add(doc); await db.SaveChangesAsync();
        db.Add(new LedgerEntry { PartyId = customer.Id, DocumentId = doc.Id, Date = doc.Date, Amount = 1234.56m, Description = doc.Number }); await db.SaveChangesAsync();
        await migrator.MigrateAsync();
        db.ChangeTracker.Clear();
        var after = await db.Documents.AsNoTracking().SingleAsync(x => x.Id == doc.Id);
        var read = await sp.GetRequiredService<DocumentReadService>().Commercial(after);
        check(after.Total == 1234.56m && !await db.Set<DocumentCommercialTerms>().AnyAsync() && read.Gross == 1234.56m && read.Discount == 0 && read.DueDate == doc.Date,
            "old totals unchanged; old documents read as zero discount, due on their date");
        var row = (await sp.GetRequiredService<AgingService>().Report(PartyKind.Customer, new DateOnly(2026, 3, 1), customer.Id)).Single();
        check(row.Documents.Single().DaysOverdue == 50 && row.Buckets[2] == 1234.56m, "old invoices age from their document date");
        await migrator.MigrateAsync(Previous);
        check(await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name = 'PriceList'").SingleAsync() == 0, "downgrade without TASK-054 data is allowed");
        await migrator.MigrateAsync();
        db.Add(new PriceList { Name = "Keep me", Kind = PriceListKind.Sales }); await db.SaveChangesAsync();
        var refused = false;
        try { await migrator.MigrateAsync(Previous); }
        catch (Microsoft.Data.SqlClient.SqlException e) when (e.Number == 51070) { refused = true; }
        check(refused && await db.Set<PriceList>().AsNoTracking().AnyAsync(x => x.Name == "Keep me"), "downgrade refused once price lists exist");
    }
}
