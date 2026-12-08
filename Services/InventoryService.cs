using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class InventoryService(ApplicationDbContext db, PostingService posting)
{
    public sealed record Consumption(InventoryBatch Batch, decimal Quantity, decimal Cost);

    // Must run inside PostingService.Atomic/Idempotent so validation and all deductions share the posting lock.
    public async Task<List<Consumption>> ConsumeItem(int itemId, decimal kg, MaterialDocument document)
    {
        await MaterialValidation.Line(db, itemId, kg, 0);
        var candidates = await db.Batches
            .Where(x => x.ItemId == itemId && x.AvailableKg > 0 && x.Date <= document.Date
                && x.DocumentLine.DocumentId != document.Id)
            .OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
        // Tracked balances also include deductions from earlier lines in this same posting.
        var available = candidates.Sum(x => x.AvailableKg);
        var name = await db.Items.Where(x => x.Id == itemId).Select(x => x.Name).SingleAsync();
        Rules.Require(available >= kg,
            $"المخزون غير كافٍ للمادة «{name}»: المطلوب {kg:0.###} كجم، والمتاح حتى تاريخ العملية {available:0.###} كجم. قلل الكمية أو سجل الوارد أولاً.");
        var result = new List<Consumption>();
        var remaining = kg;
        foreach (var batch in candidates)
        {
            var quantity = Math.Min(remaining, batch.AvailableKg);
            if (quantity <= 0) continue;
            result.Add(new(batch, quantity, Consume(batch, quantity, document)));
            remaining -= quantity;
            if (remaining == 0) break;
        }
        return result;
    }

    public async Task<InventoryBatch> Receive(MaterialDocument document, MaterialDocumentLine line, decimal cost, string batchPrefix = "LOT")
    {
        var batch = new InventoryBatch
        {
            Number = await posting.Number(batchPrefix, document.Date),
            ItemId = line.ItemId,
            DocumentLine = line,
            OriginalKg = line.Quantity,
            AvailableKg = line.Quantity,
            OriginalCost = cost,
            RemainingCost = cost,
            Date = document.Date
        };
        db.Add(batch);
        db.Add(new InventoryTransaction { Batch = batch, Document = document, Quantity = line.Quantity, Cost = cost });
        await db.SaveChangesAsync();
        return batch;
    }

    public decimal Consume(InventoryBatch batch, decimal kg, MaterialDocument document)
    {
        Rules.Weight(kg);
        Rules.Require(batch.AvailableKg >= kg, $"الدفعة {batch.Number}: المطلوب {kg:0.###} كجم، والمتاح {batch.AvailableKg:0.###} كجم. قلل الكمية أو اختر دفعة أخرى.");
        Rules.Require(document.Date >= batch.Date, "تاريخ الحركة قبل تاريخ استلام الدفعة");
        var cost = kg == batch.AvailableKg ? batch.RemainingCost : decimal.Round(batch.RemainingCost * kg / batch.AvailableKg, 6, MidpointRounding.ToZero);
        batch.AvailableKg -= kg;
        batch.RemainingCost -= cost;
        db.Add(new InventoryTransaction { Batch = batch, Document = document, Quantity = -kg, Cost = -cost });
        return cost;
    }
}
