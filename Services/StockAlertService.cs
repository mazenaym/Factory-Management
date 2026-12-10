using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Services;

// TASK-053: minimum stock / reorder thresholds and the low-stock list.
// Stock for alerts = total AvailableKg of the item across all its batches (single stock location).
// An item is "low" when it has a MinStockKg and its stock is AT OR BELOW that minimum.
public class StockAlertService(ApplicationDbContext db, PostingService posting)
{
    public static void ValidateThresholds(decimal? min, decimal? reorder, string? itemName = null)
    {
        var who = itemName == null ? "" : $" للمادة «{itemName}»";
        foreach (var v in new[] { min, reorder })
            Rules.Require(v == null || (v >= 0 && v <= 999999999 && decimal.Round(v.Value, 3) == v),
                $"الحد الأدنى وحد إعادة الطلب{who} يجب أن يكونا صفراً أو أكثر وبحد أقصى ثلاث منازل عشرية");
        Rules.Require(min == null || reorder == null || min <= reorder, $"الحد الأدنى{who} يجب ألا يزيد عن كمية إعادة الطلب");
        Rules.Require(reorder == null || min != null, $"حدد الحد الأدنى{who} قبل كمية إعادة الطلب");
    }

    public static decimal Suggested(decimal current, decimal min, decimal? reorder) => Math.Max(0, (reorder ?? min) - current);

    // Inserts or updates the item's threshold row (caller saves). Runs inside the caller's PostingService transaction.
    internal static async Task SetLevel(ApplicationDbContext db, int itemId, decimal? min, decimal? reorder)
    {
        var level = await db.Set<ItemStockLevel>().SingleOrDefaultAsync(x => x.ItemId == itemId);
        if (level == null)
        {
            if (min == null && reorder == null) return;
            db.Add(level = new ItemStockLevel { ItemId = itemId });
        }
        level.MinStockKg = min;
        level.ReorderKg = reorder;
    }

    private IQueryable<LowStockRow> Low()
    {
        return db.Set<ItemStockLevel>().AsNoTracking().Where(x => x.Item.IsActive && x.MinStockKg != null)
            .Select(x => new { Level = x, x.Item, Current = db.Batches.Where(b => b.ItemId == x.ItemId).Sum(b => (decimal?)b.AvailableKg) ?? 0 })
            .Where(x => x.Current <= x.Level.MinStockKg)
            .Select(x => new LowStockRow
            {
                ItemId = x.Item.Id, Code = x.Item.Code, Name = x.Item.Name, Category = x.Item.Category, Stage = x.Item.Stage,
                CurrentKg = x.Current, MinStockKg = x.Level.MinStockKg!.Value, ReorderKg = x.Level.ReorderKg
            });
    }

    // Navigation badge and dashboard card.
    public Task<int> LowCount() => Low().CountAsync();

    public async Task<LowStockViewModel> LowStock(string? q, MaterialStage? stage, string? category, int page, bool finance)
    {
        page = Math.Max(1, page);
        var query = Low();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(x => x.Name.Contains(q) || x.Code.Contains(q));
        if (stage.HasValue) query = query.Where(x => x.Stage == stage);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category == category);
        var rows = await query.OrderBy(x => x.CurrentKg - x.MinStockKg).ThenBy(x => x.Name).ThenBy(x => x.ItemId).Skip((page - 1) * 50).Take(51).ToListAsync();
        var model = new LowStockViewModel
        {
            Query = q, Stage = stage, Category = category, Page = page, HasNext = rows.Count > 50, Rows = rows.Take(50).ToList(),
            Total = await query.CountAsync(), ShowPurchaseData = finance,
            Categories = await db.Set<ItemStockLevel>().AsNoTracking().Where(x => x.MinStockKg != null && x.Item.Category != "").Select(x => x.Item.Category).Distinct().OrderBy(x => x).ToListAsync()
        };
        foreach (var r in model.Rows) r.SuggestedKg = Suggested(r.CurrentKg, r.MinStockKg, r.ReorderKg);
        if (finance && model.Rows.Count > 0)
        {
            // Last finalized purchase line per item, read from existing purchase documents only.
            var ids = model.Rows.Select(x => x.ItemId).ToList();
            var last = await db.Set<MaterialDocumentLine>().AsNoTracking()
                .Where(x => ids.Contains(x.ItemId) && x.Document.Kind == DocumentKind.Purchase && x.Document.Status == DocumentStatus.Finalized)
                .GroupBy(x => x.ItemId).Select(g => g.OrderByDescending(x => x.Document.Date).ThenByDescending(x => x.Id)
                    .Select(x => new { x.ItemId, x.UnitPrice, x.Document.Date, Supplier = x.Document.Party!.Name }).First()).ToListAsync();
            foreach (var r in model.Rows)
                if (last.SingleOrDefault(x => x.ItemId == r.ItemId) is { } p)
                    (r.LastPrice, r.LastPurchaseDate, r.LastSupplier) = (p.UnitPrice, p.Date, p.Supplier);
        }
        return model;
    }

    public async Task<ThresholdGridViewModel> Grid(string? q, int page)
    {
        page = Math.Max(1, page);
        var items = await db.Items.AsNoTracking().Where(x => x.IsActive && (q == null || x.Name.Contains(q) || x.Code.Contains(q)))
            .OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((page - 1) * 50).Take(51)
            .Select(x => new
            {
                x.Id, x.Code, x.Name, x.Stage, Level = db.Set<ItemStockLevel>().FirstOrDefault(l => l.ItemId == x.Id),
                Current = db.Batches.Where(b => b.ItemId == x.Id).Sum(b => (decimal?)b.AvailableKg) ?? 0
            })
            .ToListAsync();
        var shown = items.Take(50).ToList();
        return new ThresholdGridViewModel
        {
            Query = q, Page = page, HasNext = items.Count > 50,
            Rows = shown.Select(x => new ThresholdRowInput
            {
                ItemId = x.Id, OriginalRowVersion = x.Level == null ? "" : Convert.ToBase64String(x.Level.Version), MinStockKg = x.Level?.MinStockKg, ReorderKg = x.Level?.ReorderKg
            }).ToList(),
            Display = shown.Select(x => (x.Code, x.Name, x.Stage, x.Current)).ToList()
        };
    }

    // Bulk save from the grid: all rows or none (row-version checked per item).
    public Task<int> SaveThresholds(IReadOnlyList<ThresholdRowInput> rows) => posting.Atomic(async () =>
    {
        Rules.Require(rows.Count > 0 && rows.Count <= 200, "لا توجد صفوف للحفظ");
        Rules.Require(rows.Select(x => x.ItemId).Distinct().Count() == rows.Count, "المادة مكررة في الجدول");
        var ids = rows.Select(x => x.ItemId).ToList();
        var items = await db.Items.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name);
        Rules.Require(items.Count == rows.Count, "مادة غير موجودة. افتح أحدث نسخة من الجدول.");
        var levels = await db.Set<ItemStockLevel>().Where(x => ids.Contains(x.ItemId)).ToDictionaryAsync(x => x.ItemId);
        var changed = 0;
        foreach (var r in rows)
        {
            ValidateThresholds(r.MinStockKg, r.ReorderKg, items[r.ItemId]);
            var level = levels.GetValueOrDefault(r.ItemId);
            if (level == null)
            {
                // Another user created the row after this page was opened.
                Rules.Require(string.IsNullOrEmpty(r.OriginalRowVersion), RowVersionGuard.ConflictMessage);
                if (r.MinStockKg == null && r.ReorderKg == null) continue;
                db.Add(new ItemStockLevel { ItemId = r.ItemId, MinStockKg = r.MinStockKg, ReorderKg = r.ReorderKg });
                changed++;
                continue;
            }
            if (level.MinStockKg == r.MinStockKg && level.ReorderKg == r.ReorderKg) continue;
            Rules.Require(!string.IsNullOrEmpty(r.OriginalRowVersion), RowVersionGuard.ConflictMessage);
            RowVersionGuard.Apply(db, level, r.OriginalRowVersion);
            level.MinStockKg = r.MinStockKg;
            level.ReorderKg = r.ReorderKg;
            changed++;
        }
        await db.SaveChangesAsync();
        return changed;
    });
}
