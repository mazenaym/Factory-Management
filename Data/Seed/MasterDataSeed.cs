using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace PlasticFactoryManagement.Data.Seeding;

/// <summary>
/// Inserts master data (materials, production stages, expense categories, parties)
/// from Data/Seed/master-data.json. Idempotent: only rows that don't exist yet are added.
/// </summary>
public static class MasterDataSeed
{
    private sealed record ItemDto(string Code, string Name, string? Category, MaterialStage Stage, bool IsActive, string? Notes);
    private sealed record StageDto(string Name, bool IsActive);
    private sealed record CategoryDto(string Name);
    private sealed record PartyDto(PartyKind Kind, string Name, string? Phone, string? Address, string? Notes, bool IsActive);
    private sealed record MasterData(List<ItemDto>? Items, List<StageDto>? ProductionStages, List<CategoryDto>? ExpenseCategories, List<PartyDto>? Parties);

    public static async Task<int> Run(ApplicationDbContext db, string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "master-data.json");
        if (!File.Exists(path)) return 0;
        var data = JsonSerializer.Deserialize<MasterData>(await File.ReadAllTextAsync(path)) ?? new(null, null, null, null);

        var codes = (await db.Items.Select(x => x.Code).ToListAsync()).ToHashSet();
        foreach (var i in data.Items ?? [])
            if (codes.Add(i.Code))
                db.Items.Add(new Item { Code = i.Code, Name = i.Name, Category = i.Category ?? "", Stage = i.Stage, IsActive = i.IsActive, Notes = i.Notes ?? "" });

        var stages = (await db.Set<ProductionStage>().Select(x => x.Name).ToListAsync()).ToHashSet();
        foreach (var s in data.ProductionStages ?? [])
            if (stages.Add(s.Name))
                db.Add(new ProductionStage { Name = s.Name, IsActive = s.IsActive });

        var cats = (await db.Set<ExpenseCategory>().Select(x => x.Name).ToListAsync()).ToHashSet();
        foreach (var c in data.ExpenseCategories ?? [])
            if (cats.Add(c.Name))
                db.Add(new ExpenseCategory { Name = c.Name });

        var parties = (await db.Parties.Select(x => new { x.Kind, x.Name }).ToListAsync()).Select(x => (x.Kind, x.Name)).ToHashSet();
        foreach (var p in data.Parties ?? [])
            if (parties.Add((p.Kind, p.Name)))
                db.Parties.Add(new Party { Kind = p.Kind, Name = p.Name, Phone = p.Phone ?? "", Address = p.Address ?? "", Notes = p.Notes ?? "", IsActive = p.IsActive });

        return await db.SaveChangesAsync();
    }

    /// <summary>Entry point for "dotnet run -- --seed-master" (works in any environment).</summary>
    public static async Task Run(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var n = await Run(db);
        Console.WriteLine($"Master data seed complete ({n} rows added).");
    }
}
