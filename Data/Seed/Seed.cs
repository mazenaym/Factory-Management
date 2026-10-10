using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.Services;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Data.Seeding;
using PlasticFactoryManagement.Data;

public static class Seed
{
    public static async Task Run(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in new[]
        {
            "Admin",
            "Owner",
            "Employee"
        }

        )
            if (!await roles.RoleExistsAsync(r))
                await roles.CreateAsync(new IdentityRole(r));
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync("admin@factory.local");
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = "admin@factory.local",
                Email = "admin@factory.local",
                EmailConfirmed = true
            };
            var result = await users.CreateAsync(user, "Factory-Dev!2026");
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(",", result.Errors.Select(x => x.Description)));
            await users.AddToRoleAsync(user, "Admin");
        }

        if (await db.Items.AnyAsync())
            return;
        var mixed = new Item
        {
            Code = "MIX",
            Name = "بلاستيك مختلط",
            Stage = MaterialStage.Mixed
        };
        var raw = new Item
        {
            Code = "PET",
            Name = "PET خام",
            Stage = MaterialStage.SortedRaw
        };
        var crushed = new Item
        {
            Code = "PET-C",
            Name = "PET مجروش",
            Stage = MaterialStage.Crushed
        };
        var granules = new Item
        {
            Code = "PET-G",
            Name = "حبيبات PET",
            Stage = MaterialStage.Granulated
        };
        var waste = new Item
        {
            Code = "WASTE",
            Name = "هالك قابل للبيع",
            Stage = MaterialStage.SellableWaste
        };
        db.AddRange(mixed, raw, crushed, granules, waste);
        var supplier = new Party
        {
            Name = "مورد تجريبي",
            Kind = PartyKind.Supplier
        };
        var customer = new Party
        {
            Name = "عميل تجريبي",
            Kind = PartyKind.Customer
        };
        var crusher = new ProductionStage
        {
            Name = "الكسارة"
        };
        var granulator = new ProductionStage
        {
            Name = "التحبيب"
        };
        db.AddRange(supplier, customer, crusher, granulator, new Worker { Name = "عامل تجريبي", WeeklyWage = 2100, OvertimeRate = 25, StartDate = new DateOnly(2026, 1, 1) });
        foreach (var name in new[]
        {
            "إيجار",
            "كهرباء",
            "نقل داخلي",
            "نقل خارجي",
            "صيانة",
            "أخرى"
        }

        )
            db.Add(new ExpenseCategory { Name = name });
        await db.SaveChangesAsync();
        var today = BusinessClock.Today;
        var purchase = await sp.GetRequiredService<PurchaseService>().Create(new CreatePurchaseViewModel { Date = today, SupplierId = supplier.Id, Paid = 4000, Lines = [new() { ItemId = mixed.Id, Quantity = 1000, UnitPrice = 7 }] });
        var source = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == purchase);
        var sort = await sp.GetRequiredService<SortingService>().Create(new CreateSortingViewModel { Date = today, Inputs = [new() { BatchId = source.Id, Quantity = 1000 }], Lines = [new() { ItemId = raw.Id, Quantity = 850 }, new() { ItemId = waste.Id, Quantity = 100 }], WasteKg = 50, WasteReason = "شوائب الفرز" });
        var sorted = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == sort && x.ItemId == raw.Id);
        var crush = await sp.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel { Date = today, ProductionStageId = crusher.Id, Inputs = [new() { BatchId = sorted.Id, Quantity = 500 }], Lines = [new() { ItemId = crushed.Id, Quantity = 450 }], WasteKg = 50, WasteReason = "فاقد الطحن", CostPerKg = .5m });
        var cb = await db.Batches.SingleAsync(x => x.DocumentLine.DocumentId == crush);
        var gran = await sp.GetRequiredService<ProductionService>().Create(new CreateProductionViewModel { Date = today, ProductionStageId = granulator.Id, Inputs = [new() { BatchId = cb.Id, Quantity = 450 }], Lines = [new() { ItemId = granules.Id, Quantity = 420 }], WasteKg = 30, WasteReason = "فاقد التحبيب", CostPerKg = .6m });
        await sp.GetRequiredService<SalesService>().Create(new CreateSaleViewModel { Date = today, CustomerId = customer.Id, Paid = 2000, Lines = [new() { ItemId = granules.Id, Quantity = 300, UnitPrice = 12 }, new() { ItemId = waste.Id, Quantity = 20, UnitPrice = 2 }] });
        Console.WriteLine("Development seed complete: admin@factory.local / Factory-Dev!2026");
    }
}
