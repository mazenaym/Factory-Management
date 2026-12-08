using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Tests.Integration;

public static class ProfitabilityReportTests
{
    public static async Task RunIsolated(IServiceProvider provider, string connectionString, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString)
        { InitialCatalog = "PlasticFactory_Profitability_Test_" + Guid.NewGuid().ToString("N") };
        db.Database.SetConnectionString(cs.ConnectionString);
        try
        {
            await db.Database.MigrateAsync();
            await Run(db, scope.ServiceProvider, check, reject);
            foreach (var batch in await db.Batches.AsNoTracking().ToListAsync())
            {
                check(batch.AvailableKg == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Quantity), "profit report fixture stock reconciliation " + batch.Number);
                check(batch.RemainingCost == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Cost), "profit report fixture cost reconciliation " + batch.Number);
            }
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var october = new DateOnly(2040, 10, 1); var november = october.AddMonths(1);
        var raw = new Item { Code = "PROFIT-RAW", Name = "Profit material", Stage = MaterialStage.SortedRaw };
        var finished = new Item { Code = "PROFIT-FIN", Name = "Profit material", Stage = MaterialStage.Granulated };
        var waste = new Item { Code = "PROFIT-WASTE", Name = "Profit waste", Stage = MaterialStage.SellableWaste };
        var crushed = new Item { Code = "PROFIT-WIP", Name = "Profit WIP", Stage = MaterialStage.Crushed };
        var prices = new Item { Code = "PROFIT-PRICES", Name = "Weighted price", Stage = MaterialStage.Granulated };
        var supplier = new Party { Name = "Profit supplier", Kind = PartyKind.Supplier };
        var customer = new Party { Name = "Profit customer", Kind = PartyKind.Customer };
        var otherCustomer = new Party { Name = "Profit other customer", Kind = PartyKind.Customer };
        var stage = new ProductionStage { Name = "Profit alternative stage" };
        var category = new ExpenseCategory { Name = "Profit unresolved overhead" };
        db.AddRange(raw, finished, waste, crushed, prices, supplier, customer, otherCustomer, stage, category);
        await db.SaveChangesAsync();
        var purchase = services.GetRequiredService<PurchaseService>(); var sale = services.GetRequiredService<SalesService>();
        var report = services.GetRequiredService<ProfitabilityReportService>();
        async Task<InventoryBatch> Buy(Item item, decimal kg, decimal price, DateOnly date)
        {
            var id = await purchase.Create(new CreatePurchaseViewModel { Date = date, SupplierId = supplier.Id, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price }] });
            return await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == id);
        }
        async Task<InventoryBatch> Open(Item item, decimal kg, decimal cost)
        {
            var id = await services.GetRequiredService<OpeningInventoryService>().Create(new CreateOpeningInventoryViewModel { Date = october, ItemId = item.Id, Stage = item.Stage, Quantity = kg, HistoricalCost = cost });
            return await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == id);
        }
        async Task<int> Sell(Item item, InventoryBatch batch, decimal kg, decimal price, DateOnly date, int? party = null) => await sale.Create(new CreateSaleViewModel
        { Date = date, CustomerId = party ?? customer.Id, Lines = [new() { ItemId = item.Id, Quantity = kg, UnitPrice = price, Allocations = [new() { BatchId = batch.Id, Quantity = kg }] }] });
        ProfitabilityFilter Filter(string section, int? item = null) => new() { Section = section, From = november, To = november.AddMonths(1).AddDays(-1), ItemId = item };
        decimal? Total(ProfitabilityReportViewModel r, string label) => r.Totals.Single(x => x.Label == label).Value;
        decimal Cell(string value) => decimal.Parse(value, CultureInfo.CurrentCulture);

        var a = await Buy(raw, 100, 10, october); var b = await Open(raw, 100, 2000);
        var production = await services.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel
        {
            Date = october.AddDays(19), ProductionStageId = stage.Id, OtherDirectCost = 300,
            Inputs = [new() { BatchId = a.Id, Quantity = 40 }, new() { BatchId = b.Id, Quantity = 40 }],
            Lines = [new() { ItemId = finished.Id, Quantity = 70 }, new() { ItemId = waste.Id, Quantity = 10 }]
        });
        var output = await db.Batches.AsNoTracking().SingleAsync(x => x.DocumentLine.DocumentId == production && x.ItemId == finished.Id);
        var saleId = await Sell(finished, output, 35, 50, november.AddDays(9));
        var material = await report.Get(Filter("Material", finished.Id));
        check(Total(material, "إيراد البيع") == 1750 && Total(material, "تكلفة البضاعة المباعة") == 656.25m && Total(material, "مجمل الربح") == 1093.75m,
            "November profitability consumes October carried costs and direct cost exactly once");
        check(Total(material, "بيع كجم") == 35 && Total(material, "متوسط بيع / كجم") == 50 && Total(material, "متوسط تكلفة مباعة / كجم") == 18.75m
            && Total(material, "هامش مجمل الربح %") == 62.5m, "material weighted selling price COGS and revenue margin reconcile");
        check(material.Rows.Single()[0].EndsWith(" / " + finished.Id) && material.Rows.Single()[1] == Labels.Name(MaterialStage.Granulated), "same-name raw and finished material are separate stage-aware IDs");
        var sourceFilter = Filter("Source"); sourceFilter.BatchId = a.Id;
        var source = await report.Get(sourceFilter); var row = source.Rows.Single();
        check(row[3] == 100m.ToDisplayNumber() && row[4] == 1000m.ToDisplayNumber() && row[5] == 40m.ToDisplayNumber() && row[6] == 82.5m.ToDisplayNumber(),
            "source report separates original consumed and attributable remaining downstream quantity");
        check(row[8] == 875m.ToDisplayNumber() && row[9] == 328.125m.ToDisplayNumber() && row[10] == 546.875m.ToDisplayNumber() && row[11] == 1021.875m.ToDisplayNumber() && row[12].Contains("جزئية"),
            "source report separates realized estimated profit from remaining inventory value");
        var otherSourceFilter = Filter("Source"); otherSourceFilter.BatchId = b.Id;
        var otherSource = await report.Get(otherSourceFilter);
        check(otherSource.Rows.Single()[11] == 1621.875m.ToDisplayNumber() && otherSource.Rows.Single()[2].Contains("افتتاح"), "opening source keeps historical value and does not invent supplier");
        check(Total(source, "إيراد البيع") + Total(otherSource, "إيراد البيع") == 1750 && Total(source, "تكلفة البضاعة المباعة") + Total(otherSource, "تكلفة البضاعة المباعة") == 656.25m,
            "source-batch attribution reconciles exactly to actual saved sale revenue and COGS");
        check(source.Notices.Any(x => x.Contains("تقدير محاسبي")), "mixed source attribution is explicitly accounting estimate");
        var supplierFilter = Filter("Material", finished.Id); supplierFilter.SupplierId = supplier.Id;
        var supplierReport = await report.Get(supplierFilter);
        check(Total(supplierReport, "إيراد البيع") == 875 && Total(supplierReport, "تكلفة البضاعة المباعة") == 328.125m,
            "supplier filter selects mixed-sale source contribution consistently in rows and totals");
        var stageFilter = Filter("Material"); stageFilter.Stage = MaterialStage.SortedRaw;
        var stageReport = await report.Get(stageFilter);
        check(stageReport.Rows.Count == 0 && Total(stageReport, "إيراد البيع") == 0 && Total(stageReport, "متوسط بيع / كجم") == null,
            "stage filter does not substitute raw purchase price for finished sales");
        var excludedCustomer = Filter("Material", finished.Id); excludedCustomer.CustomerId = otherCustomer.Id;
        check((await report.Get(excludedCustomer)).Rows.Count == 0, "customer filter applies to realized material rows and totals");
        var inventoryFilter = Filter("Valuation"); inventoryFilter.From = october; inventoryFilter.To = november.AddMonths(1).AddDays(-1); inventoryFilter.SupplierId = supplier.Id;
        var inventory = await report.Get(inventoryFilter);
        check(Total(inventory, "قيمة حالية للدفعات المستلمة بالفترة") == 1021.875m && Total(inventory, "رصيد حالي كجم للدفعات المستلمة بالفترة") == 82.5m,
            "supplier inventory includes raw and attributable downstream finished and waste stock");
        check(inventory.Rows.Select(x => x[0]).ToHashSet().SetEquals(new[] { "خامات", "منتج تام", "هالك قابل للبيع" }), "inventory valuation uses confirmed raw finished and sellable-waste categories");
        var novemberOnly = Filter("Valuation", finished.Id);
        check(Total(await report.Get(novemberOnly), "قيمة حالية للدفعات المستلمة بالفترة") == 0, "inventory date filter selects receipt cohort rather than fabricated historical closing");
        check(inventory.Notices.Any(x => x.Contains("ليس قيمة المخزون كما كانت")), "current inventory receipt-cohort date semantics disclosed");
        await Open(crushed, 20, 400);
        var wip = Filter("Valuation", crushed.Id); wip.From = october;
        check((await report.Get(wip)).Rows.Single()[0] == "تحت التشغيل", "crushed stage is approved work-in-progress grouping");
        var allInventory = await report.Get(new ProfitabilityFilter { Section = "Valuation" });
        check(Total(allInventory, "خامات — قيمة") == 1800 && Total(allInventory, "منتج تام — قيمة") == 656.25m && Total(allInventory, "هالك قابل للبيع — قيمة") == 187.5m
            && Total(allInventory, "تحت التشغيل — قيمة") == 400 && Total(allInventory, "قيمة حالية للدفعات المستلمة بالفترة") == 3043.75m,
            "default inventory covers every receipt and category totals reconcile to full current stock value");

        db.Add(new Expense { Date = november, ExpenseCategoryId = category.Id, Amount = 100, Description = "Historical unknown overhead" });
        db.Add(new Expense { Date = november, ExpenseCategoryId = category.Id, Amount = 300, Description = "Historical unknown linked cost", DocumentId = production }); await db.SaveChangesAsync();
        var monthly = await report.Get(Filter("Monthly", finished.Id));
        check(Total(monthly, "مجمل الربح") == 1093.75m && Total(monthly, "نتيجة التشغيل") == null && Total(monthly, "مصروفات فترة معتمدة") == null,
            "unclassified overhead and linked expense do not silently deduct cost twice or claim final operating result");
        check(Total(monthly, "صافي مصروفات مسجلة غير مصنفة — كل المصنع") == 400 && monthly.Notices.Any(x => x.Contains("غير محددة")), "unallocated unapproved overhead is disclosed separately");
        check(monthly.Rows.Single()[6].Contains("غير متاح") && monthly.Rows.Single()[7] == "—", "material slice does not invent receivable allocation or finalized operating result");
        var periodExpense = new Expense { Date = october, ExpenseCategoryId = category.Id, Amount = 25, Description = "Cross-month expense reversal" };
        db.Add(periodExpense); await db.SaveChangesAsync();
        db.Add(new FinancialCorrection { ExpenseId = periodExpense.Id, Date = november, Amount = -25, Reason = "Dated fixture correction" }); await db.SaveChangesAsync();
        var expenseFilter = Filter("Expenses"); expenseFilter.From = october;
        var expenseReport = await report.Get(expenseFilter);
        check(Total(expenseReport, "مصروفات أصلية مسجلة") == 425 && Total(expenseReport, "عكس مصروفات بتاريخ التصحيح") == -25 && Total(expenseReport, "صافي حركات غير مصنفة") == 400,
            "expenses retain original and dated signed reversal exactly once");
        check(expenseReport.Rows.Single(x => x[0] == october.ToString("yyyy-MM-dd"))[6] == 25m.ToDisplayNumber() && Cell(expenseReport.Rows.Single(x => x[5].Contains("عكس"))[6]) == -25,
            "expense reversal stays in its correction month instead of deleting original period");
        var customerMonthly = Filter("Monthly"); customerMonthly.CustomerId = customer.Id;
        await services.GetRequiredService<LedgerService>().Pay(new RecordPaymentViewModel { PartyId = customer.Id, DocumentId = saleId, Date = november.AddDays(10), Amount = 200, Method = PaymentMethod.Cash });
        var cashReport = await report.Get(customerMonthly);
        check(Total(cashReport, "إيراد البيع") == 1750 && Total(cashReport, "صافي التحصيل — نقد/بنك/شيك مصروف") == 200 && Total(cashReport, "ذمم العملاء حتى تاريخ النهاية") == 1550,
            "cash collection is not revenue and receivables reflect actual dated ledger settlement");
        check(!cashReport.Totals.Any(x => x.Label.StartsWith("قيمة مخزون")), "customer filter does not pretend to own unsold inventory");
        var factory = await report.Get(Filter("Monthly"));
        check(Total(factory, "ذمم الموردين حتى تاريخ النهاية") == 1000 && Total(factory, "ذمم العملاء حتى تاريخ النهاية") == 1550
            && Total(factory, "صافي التحصيل — نقد/بنك/شيك مصروف") == 200 && Total(factory, "قيمة مخزون حالية للمصادر والأصناف المطابقة — ليست رصيد نهاية الشهر") == 3043.75m,
            "factory report separates receivables payables collections and current inventory from revenue and gross profit");
        var purchaseMonth = Filter("Monthly", raw.Id); purchaseMonth.From = october; purchaseMonth.To = october.AddMonths(1).AddDays(-1);
        check(Total(await report.Get(purchaseMonth), "تكلفة البضاعة المباعة") == 0, "unsold October purchases are not deducted as period COGS");

        var priceA = await Buy(prices, 100, 10, october); var priceB = await Buy(prices, 300, 20, october.AddDays(1));
        await Sell(prices, priceA, 50, 30, october.AddDays(2));
        await Sell(prices, priceA, 50, 40, november); await Sell(prices, priceB, 50, 40, november);
        var priceFilter = Filter("Prices", prices.Id); priceFilter.From = october;
        var priceReport = await report.Get(priceFilter);
        var octPrices = priceReport.Rows.Single(x => x[2] == "2040-10"); var novPrices = priceReport.Rows.Single(x => x[2] == "2040-11");
        check(octPrices[4] == 17.5m.ToDisplayNumber() && octPrices[6] == 30m.ToDisplayNumber() && novPrices[7] == 15m.ToDisplayNumber() && novPrices[8] == 25m.ToDisplayNumber(),
            "monthly prices use quantity-weighted purchase and sale averages with historical finished COGS per KG");
        check(novPrices[4] == "—" && novPrices[9] == "—" && novPrices[10] == 33.333333m.ToDisplayNumber() && novPrices[11] == 50m.ToDisplayNumber(),
            "price changes compare immediate previous calendar month and missing quantities do not divide by zero");
        var novemberPrice = await report.Get(Filter("Prices", prices.Id));
        check(novemberPrice.Rows.Single().SequenceEqual(novPrices), "previous-month comparator loads outside selected reporting dates");
        var partialPrice = Filter("Prices", prices.Id); partialPrice.From = october.AddDays(1); partialPrice.To = october.AddMonths(1).AddDays(-1);
        var partialReport = await report.Get(partialPrice);
        check(partialReport.Rows.Single()[3] == 300m.ToDisplayNumber() && partialReport.Rows.Single()[4] == 20m.ToDisplayNumber()
            && Total(partialReport, "شراء كجم") == 300 && Total(partialReport, "قيمة مشتريات الفترة") == 6000,
            "partial-month date filters affect weighted purchase rows and full-result totals consistently");
        var nextPrice = Filter("Prices", prices.Id); nextPrice.From = november.AddMonths(1); nextPrice.To = nextPrice.From.Value.AddMonths(1).AddDays(-1);
        check((await report.Get(nextPrice)).Rows.Count == 0, "empty quantity month has no invented pricing baseline");
        var rawPrices = Filter("Prices", raw.Id); rawPrices.From = october;
        check((await report.Get(rawPrices)).Rows.Single()[6] == "—", "raw purchase report does not borrow similarly named finished selling price");

        var snapshot = JsonSerializer.Serialize(await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost, x.Version }).ToListAsync());
        var docs = await db.Documents.CountAsync(); var ledger = await db.Set<LedgerEntry>().CountAsync();
        foreach (var section in ProfitabilityReportService.Sections.Keys) await report.Get(Filter(section));
        check(snapshot == JsonSerializer.Serialize(await db.Batches.AsNoTracking().OrderBy(x => x.Id).Select(x => new { x.Id, x.AvailableKg, x.RemainingCost, x.Version }).ToListAsync())
            && docs == await db.Documents.CountAsync() && ledger == await db.Set<LedgerEntry>().CountAsync(), "all profitability reports are read-only and never revalue posted stock or finance");
        await services.GetRequiredService<CancellationService>().Cancel(saleId, "Report current-status cancellation");
        var cancelled = await report.Get(Filter("Material", finished.Id));
        check(cancelled.Rows.Count == 0 && Total(cancelled, "إيراد البيع") == 0 && cancelled.Notices.Any(x => x.Contains("حتى لو أُلغي لاحقاً")),
            "sale cancellation follows explicitly documented current-status reporting rule");

        var badDate = Filter("Material"); badDate.To = badDate.From!.Value.AddDays(-1);
        await reject(() => report.Get(badDate), "report rejects reversed date range");
        var badCustomer = Filter("Valuation"); badCustomer.CustomerId = customer.Id;
        await reject(() => report.Get(badCustomer), "inventory rejects unsupported customer filter rather than silently ignoring it");
        var badExpense = Filter("Expenses", finished.Id);
        await reject(() => report.Get(badExpense), "unclassified expense report rejects invented material allocation");
        var badSource = Filter("Source"); badSource.BatchId = output.Id;
        await reject(() => report.Get(badSource), "source filter requires purchase or opening root");
        var reversible = await Open(prices, 2, 4);
        var reversibleSale = await Sell(prices, reversible, 1, 5, november);
        await services.GetRequiredService<CancellationService>().Cancel(reversibleSale, "Undo source consumption");
        var reversibleFilter = Filter("Source"); reversibleFilter.BatchId = reversible.Id;
        check((await report.Get(reversibleFilter)).Rows.Single()[5] == 0m.ToDisplayNumber(), "source consumption nets exact sale reversal rather than counting receipt reversal as usage");
        var reversibleDocument = await db.Batches.Where(x => x.Id == reversible.Id).Select(x => x.DocumentLine.DocumentId).SingleAsync();
        await reject(() => services.GetRequiredService<CancellationService>().Cancel(reversibleDocument, "Retain dependency history"), "source reversal still respects existing later-movement guard after reversed sale");
        var unused = await Open(prices, 2, 4);
        var unusedDocument = await db.Batches.Where(x => x.Id == unused.Id).Select(x => x.DocumentLine.DocumentId).SingleAsync();
        await services.GetRequiredService<CancellationService>().Cancel(unusedDocument, "Unused source reversal");
        reversibleFilter.BatchId = unused.Id;
        check((await report.Get(reversibleFilter)).Rows.Count == 0, "cancelled source receipt is excluded by current finalized-status rule");

        // More than one page, with independent material IDs and identical display names.
        for (var i = 0; i < 51; i++)
        {
            var item = new Item { Code = "PROFIT-PAGE-" + i, Name = "Repeated paged material", Stage = MaterialStage.Granulated };
            db.Add(item); await db.SaveChangesAsync(); var batch = await Open(item, 1, 2); await Sell(item, batch, 1, 5, november, otherCustomer.Id);
        }
        var paging = Filter("Material"); paging.CustomerId = otherCustomer.Id;
        var first = await report.Get(paging); paging.Page = 2; var second = await report.Get(paging);
        check(first.Rows.Count == 50 && second.Rows.Count == 1 && first.RowCount == 51 && second.RowCount == 51,
            "material report pagination retains 51 independent same-name item IDs");
        check(Total(first, "إيراد البيع") == 255 && Total(second, "إيراد البيع") == 255 && Total(first, "تكلفة البضاعة المباعة") == 102
            && first.Rows.Sum(x => Cell(x[3])) + second.Rows.Sum(x => Cell(x[3])) == 255, "filtered summary totals cover every page and reconcile to detail rows");
        await db.Set<BatchOrigin>().Where(x => x.BatchId == priceA.Id).ExecuteDeleteAsync();
        var missingOrigins = Filter("Source"); missingOrigins.BatchId = priceA.Id;
        await reject(() => report.Get(missingOrigins), "source report stops on missing ancestry evidence instead of fabricating attributed profit");
        check(Total(await report.Get(Filter("Material", prices.Id)), "تكلفة البضاعة المباعة") == 1500,
            "actual material COGS remains available independently of blocked source ancestry");
    }
}
