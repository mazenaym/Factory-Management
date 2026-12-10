using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Tests.Integration;
using PlasticFactoryManagement.Tests.Payroll;

public static class FactoryFlowTests
{
    public static async Task Run(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var cs = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            InitialCatalog = "PlasticFactory_Test_" + Guid.NewGuid().ToString("N")
        };
        db.Database.SetConnectionString(cs.ConnectionString);
        await db.Database.MigrateAsync();
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok)
                throw new Exception("FAIL: " + name);
            Console.WriteLine("PASS: " + name);
            count++;
        }

        async Task Reject(Func<Task> fn, string name)
        {
            try
            {
                await fn();
            }
            catch (BusinessException)
            {
                Check(true, name);
                return;
            }

            throw new Exception("Expected rejection: " + name);
        }

        try
        {
            var supplier = new Party
            {
                Name = "Supplier",
                Kind = PartyKind.Supplier
            };
            var customer = new Party
            {
                Name = "Customer",
                Kind = PartyKind.Customer
            };
            var mixed = new Item
            {
                Code = "M",
                Name = "Mixed"
            };
            var raw = new Item
            {
                Code = "R",
                Name = "Raw",
                Stage = MaterialStage.SortedRaw
            };
            var crush = new Item
            {
                Code = "C",
                Name = "Crushed",
                Stage = MaterialStage.Crushed
            };
            var final = new Item
            {
                Code = "F",
                Name = "Final",
                Stage = MaterialStage.Granulated
            };
            var waste = new Item
            {
                Code = "W",
                Name = "Waste",
                Stage = MaterialStage.SellableWaste
            };
            var stage = new ProductionStage
            {
                Name = "Crusher"
            };
            db.AddRange(supplier, customer, mixed, raw, crush, final, waste, stage);
            await db.SaveChangesAsync();
            var date = new DateOnly(2026, 10, 1);
            var ps = sp.GetRequiredService<PurchaseService>();
            var production = sp.GetRequiredService<ProductionService>();
            var sorting = sp.GetRequiredService<SortingService>();
            var sales = sp.GetRequiredService<SalesService>();
            var ledger = sp.GetRequiredService<LedgerService>();
            var p1 = await ps.Create(new CreatePurchaseViewModel { Date = date, SupplierId = supplier.Id, Paid = 400, Lines = [new() { ItemId = mixed.Id, Quantity = 200, UnitPrice = 7 }] });
            var p2 = await ps.Create(new CreatePurchaseViewModel { Date = date, SupplierId = supplier.Id, Lines = [new() { ItemId = mixed.Id, Quantity = 300, UnitPrice = 8 }] });
            Check(await db.Batches.SumAsync(x => x.AvailableKg) == 500, "purchase stock");
            Check(await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount) == 3400, "credit and partial supplier balance");
            var a = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == p1);
            var b = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == p2);
            var sort = await sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = date, Inputs = [new() { BatchId = a.Id, Quantity = 200 }, new() { BatchId = b.Id, Quantity = 300 }], Lines = [new() { ItemId = raw.Id, Quantity = 450 }, new() { ItemId = waste.Id, Quantity = 25 }], WasteKg = 25, WasteReason = "loss" });
            var r = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == sort && x.ItemId == raw.Id);
            Check(r.AvailableKg == 450, "sorting output");
            Check(await db.Set<BatchOrigin>().Where(x => x.BatchId == r.Id && x.SourceBatchId == a.Id).Select(x => x.Quantity).SingleAsync() == 180, "proportional multi-source lineage");
            Check(await db.Batches.Where(x => x.DocumentLine.DocumentId == sort).SumAsync(x => x.OriginalCost) == 3800, "waste cost absorbed");
            await Reject(() => sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = date, Inputs = [new() { BatchId = r.Id, Quantity = 100 }], Lines = [new() { ItemId = crush.Id, Quantity = 101 }] }), "reject output exceeds input");
            var cr = await production.Create(new CreateProductionViewModel { ProductionStageId = stage.Id, Date = date, Inputs = [new() { BatchId = r.Id, Quantity = 300 }], Lines = [new() { ItemId = crush.Id, Quantity = 270 }], WasteKg = 30, WasteReason = "loss", CostPerKg = .5m });
            var c = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == cr);
            Check((await db.Batches.FindAsync(r.Id))!.AvailableKg == 150, "partial batch consumption");
            var gr = await production.Create(new CreateProductionViewModel { ProductionStageId = stage.Id, Date = date, Inputs = [new() { BatchId = c.Id, Quantity = 270 }], Lines = [new() { ItemId = final.Id, Quantity = 250 }], WasteKg = 20, WasteReason = "loss", CostPerKg = 1 });
            var g = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == gr);
            Check(await db.Set<BatchOrigin>().Where(x => x.BatchId == g.Id && x.SourceBatchId == a.Id).Select(x => x.Quantity).SingleAsync() == 100, "multi-level lineage");
            var sale = await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date, Paid = 1000, Lines = [new() { ItemId = final.Id, Quantity = 200, UnitPrice = 12 }] });
            Check(await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == sale).SumAsync(x => x.Quantity) == 200, "persisted FIFO sale allocation");
            Check(await db.Set<LedgerEntry>().Where(x => x.PartyId == customer.Id).SumAsync(x => x.Amount) == 1400, "customer credit");
            var before = await db.Documents.CountAsync();
            await Reject(() => sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date, Lines = [new() { ItemId = final.Id, Quantity = 10, UnitPrice = 1 }, new() { ItemId = final.Id, Quantity = 1000, UnitPrice = 1 }] }), "insufficient stock rollback");
            Check(await db.Documents.CountAsync() == before && (await db.Batches.FindAsync(g.Id))!.AvailableKg == 50, "atomic rollback");
            await sales.Create(new CreateSaleViewModel { CustomerId = customer.Id, Date = date, Lines = [new() { ItemId = final.Id, Quantity = 10, UnitPrice = 12, Allocations = [new() { BatchId = g.Id, Quantity = 10 }] }] });
            Check((await db.Batches.FindAsync(g.Id))!.AvailableKg == 40, "manual allocation");
            var saleSources = (await sp.GetRequiredService<SalesTraceabilityService>().Sources(sale)).Values.SelectMany(x => x).ToList();
            Check(saleSources.Sum(x => x.SoldKg) == 200 && saleSources.Single(x => x.SourceBatchId == a.Id).SoldKg == 80, "sale origins remain historical after later consumption");
            var expenseCategory = new ExpenseCategory { Name = "Maintenance" };
            db.Add(expenseCategory);
            await db.SaveChangesAsync();
            await sp.GetRequiredService<ExpenseService>().Create(new CreateExpenseViewModel { AccountingTreatment = ExpenseAccountingTreatment.PeriodOperating, Date = date, CategoryId = expenseCategory.Id, Name = "Repair", Amount = 50, Notes = "Retained maintenance notes" });
            db.ChangeTracker.Clear();
            Check(await db.Set<Expense>().AnyAsync(x => x.Notes == "Retained maintenance notes"), "expense notes persisted");
            await ledger.Pay(new RecordPaymentViewModel { PartyId = customer.Id, Date = date, Amount = 500 });
            await ledger.Pay(new RecordPaymentViewModel { PartyId = supplier.Id, Date = date, Amount = 400 });
            Check(await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount) == 3000, "supplier payment");
            await sp.GetRequiredService<ChequeService>().Create(new CreateChequeViewModel { PartyId = customer.Id, Amount = 300, Date = date, DueDate = date, Reference = "CH1", Bank = "Bank" });
            var cheque = await db.Set<Cheque>().SingleAsync();
            var balance = await db.Set<LedgerEntry>().Where(x => x.PartyId == customer.Id).SumAsync(x => x.Amount);
            await sp.GetRequiredService<ChequeService>().ChangeStatus(cheque.Id, ChequeStatus.Cashed);
            Check(await db.Set<LedgerEntry>().Where(x => x.PartyId == customer.Id).SumAsync(x => x.Amount) == balance - 300, "cheque settles on cashing");
            await Reject(() => sp.GetRequiredService<ChequeService>().ChangeStatus(cheque.Id, ChequeStatus.Cashed), "cheque settles once");
            await sp.GetRequiredService<AssociationService>().Create(new CreateAssociationViewModel { Name = "Test", Date = new DateOnly(2026, 1, 1), Amount = 5000, Months = 3, PayoutTurn = 2, PaymentDay = 31 });
            Check(await db.Set<AssociationInstallment>().AnyAsync(x => x.DueDate == new DateOnly(2026, 2, 28)), "month-end association dates");
            await PayrollCalculationTests.Run(db, sp, date, Check, Reject);
            await DailyAttendanceTests.Run(db, sp, date, Check, Reject);
            var special = new Item
            {
                Code = "CONC",
                Name = "Concurrency"
            };
            db.Add(special);
            await db.SaveChangesAsync();
            var cp = await ps.Create(new CreatePurchaseViewModel { Date = date, SupplierId = supplier.Id, Lines = [new() { ItemId = special.Id, Quantity = 100, UnitPrice = 1 }] });
            async Task<bool> CompetingSale()
            {
                using var other = provider.CreateScope();
                var od = other.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                od.Database.SetConnectionString(cs.ConnectionString);
                try
                {
                    await other.ServiceProvider.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { Date = date, CustomerId = customer.Id, Lines = [new() { ItemId = special.Id, Quantity = 75, UnitPrice = 2 }] });
                    return true;
                }
                catch (BusinessException)
                {
                    return false;
                }
            }

            var races = await Task.WhenAll(CompetingSale(), CompetingSale());
            Check(races.Count(x => x) == 1, "concurrent sales only one succeeds");
            db.ChangeTracker.Clear();
            Check(await db.Batches.Where(x => x.ItemId == special.Id).SumAsync(x => x.AvailableKg) == 25, "concurrent stock stays nonnegative");
            var replay = new CreatePurchaseViewModel
            {
                Date = date,
                SupplierId = supplier.Id,
                Lines = [new()
                {
                    ItemId = special.Id,
                    Quantity = 10,
                    UnitPrice = 3
                }

                ]
            };
            var replayId = await ps.Create(replay);
            Check(await ps.Create(replay) == replayId, "purchase request idempotency");
            var fifo = await sales.Create(new CreateSaleViewModel { Date = date, CustomerId = customer.Id, Lines = [new() { ItemId = special.Id, Quantity = 30, UnitPrice = 4 }] });
            var allocations = await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == fifo).OrderBy(x => x.BatchId).ToListAsync();
            Check(allocations.Count == 2 && allocations[0].Quantity == 25 && allocations[1].Quantity == 5, "FIFO spans oldest batches");
            var cancel = sp.GetRequiredService<CancellationService>();
            await cancel.Cancel(fifo, "test");
            Check(await db.Batches.Where(x => x.ItemId == special.Id).SumAsync(x => x.AvailableKg) == 35, "sale reversal restores inventory");
            await Reject(() => cancel.Cancel(p1, "test"), "cannot cancel consumed purchase");
            await Reject(() => cancel.Cancel(replayId, "test"), "purchase with historical movements cannot be cancelled");
            await sp.GetRequiredService<ChequeService>().Create(new CreateChequeViewModel { PartyId = supplier.Id, Amount = 100, Date = date, DueDate = date, Reference = "CH-RETURN", Bank = "Bank" });
            var returned = await db.Set<Cheque>().SingleAsync(x => x.Number == "CH-RETURN");
            var supplierBalance = await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount);
            await sp.GetRequiredService<ChequeService>().ChangeStatus(returned.Id, ChequeStatus.Returned);
            Check(await db.Set<LedgerEntry>().Where(x => x.PartyId == supplier.Id).SumAsync(x => x.Amount) == supplierBalance, "returned pending cheque does not settle debt");
            var installment = await db.Set<AssociationInstallment>().OrderBy(x => x.Id).FirstAsync();
            await sp.GetRequiredService<AssociationService>().PayInstallment(installment.Id, 1000, date, Guid.NewGuid());
            Check(await db.Set<AssociationPayment>().Where(x => x.AssociationInstallmentId == installment.Id).SumAsync(x => x.Amount) == 1000, "association partial payment");
            await Reject(() => sp.GetRequiredService<AssociationService>().PayInstallment(installment.Id, 5000, date, Guid.NewGuid()), "association overpayment rejected");
            var prices = await sp.GetRequiredService<ReportService>().Get("Prices", date, date, 1, itemId: mixed.Id);
            Check(prices.Rows.Single()[3] == "7.6", "monthly prices weighted by kilograms");
            Check(await db.Set<BatchOrigin>().Where(x => x.BatchId == g.Id).SumAsync(x => x.Quantity) == 250, "origin attribution conserves output mass");
            var workbench = sp.GetRequiredService<WorkbenchReadService>();
            var daily = await workbench.Daily(date, date);
            Check(daily.Metrics["المخزون الحالي كجم"] == await db.Batches.SumAsync(x => x.AvailableKg), "consolidated dashboard uses current inventory");
            var accounts = await workbench.Accounts("customers", null, 1);
            Check(accounts.Parties.Single(x => x.Id == customer.Id).Balance == await db.Set<LedgerEntry>().Where(x => x.PartyId == customer.Id).SumAsync(x => x.Amount), "accounts hub preserves ledger balances");
            var materialView = await workbench.Materials(g.ItemId, null, 1);
            Check(materialView.Selected!.Quantity == await db.Batches.Where(x => x.ItemId == g.ItemId).SumAsync(x => x.AvailableKg), "material workbench uses total available material stock");
            await PlasticFactoryManagement.Tests.Finance.AssociationOverviewTests.Run(db, sp, Check);
            await PlasticFactoryManagement.Tests.Finance.AssociationEditingTests.Run(db, sp, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.FinancialIdempotencyTests.Run(db, sp, Check, Reject);
            await CoreReplayTests.Run(db, sp, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.FinancialCorrectionTests.Run(db, sp, Check, Reject);
            await MasterDataConcurrencyTests.Run(db, sp, Check, Reject);
            await AttendanceCorrectionTests.Run(db, sp, Check, Reject);
            await OpeningInventoryTests.Run(db, sp, Check, Reject);
            await ProductionCostAllocationTests.Run(db, sp, Check, Reject);
            await SalesCogsTests.Run(db, sp, Check, Reject);
            await SalesCogsMigrationTests.Run(provider, cs.ConnectionString, Check);
            await ProfitabilityReportTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.ExpenseClassificationTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.ExpenseClassificationMigrationTests.Run(provider, cs.ConnectionString, Check);
            await CrossMonthFactoryTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await MaterialStockTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.PurchaseExpenseTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.TreasuryTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Finance.TreasuryTypesTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Accounting.AccountingTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Accounting.FiscalPeriodTests.RunIsolated(provider, cs.ConnectionString, Check, Reject);
            await PlasticFactoryManagement.Tests.Inventory.StockControlTests.RunIsolated(provider, cs.ConnectionString, Check, Reject); // TASK-053
            await PlasticFactoryManagement.Tests.Commercial.CommercialTermsTests.RunIsolated(provider, cs.ConnectionString, Check, Reject); // TASK-054
            await PlasticFactoryManagement.Tests.Returns.ReturnTests.RunIsolated(provider, cs.ConnectionString, Check, Reject); // TASK-055
            await PlasticFactoryManagement.Tests.Orders.OrderTests.RunIsolated(provider, cs.ConnectionString, Check, Reject); // TASK-056
            await PlasticFactoryManagement.Tests.Export.ExportTests.RunIsolated(provider, cs.ConnectionString, Check, Reject); // TASK-058
            var batches = await db.Batches.ToListAsync();
            foreach (var batch in batches)
            {
                Check(batch.AvailableKg == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Quantity), "stock reconciliation " + batch.Number);
                Check(batch.RemainingCost == await db.Set<InventoryTransaction>().Where(x => x.BatchId == batch.Id).SumAsync(x => x.Cost), "stock cost reconciliation " + batch.Number);
            }
            await PayrollCalculationTests.RunPeriod(db, sp, date, Check, Reject);
            Console.WriteLine($"{count} checks passed.");
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}


