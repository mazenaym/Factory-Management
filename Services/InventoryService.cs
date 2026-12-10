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

    // ---------------------------------------------------------------- TASK-053 stock counts and manual adjustments
    // Both run inside PostingService.Atomic/Idempotent. Signed kg: negative = loss (consumed at proportional cost, the
    // final consumption takes the residual), positive = gain (added at the batch's current unit cost; no revaluation).
    public decimal Adjust(InventoryBatch batch, decimal signedKg, MaterialDocument document) =>
        signedKg < 0 ? -Consume(batch, -signedKg, document) : Gain(batch, signedKg, document);

    public decimal Gain(InventoryBatch batch, decimal kg, MaterialDocument document)
    {
        Rules.Weight(kg);
        Rules.Require(document.Date >= batch.Date, "تاريخ الحركة قبل تاريخ استلام الدفعة");
        // CK_Batch_Quantity keeps AvailableKg <= OriginalKg, which traceability (BatchOrigin/lineage weights) relies on.
        Rules.Require(batch.AvailableKg + kg <= batch.OriginalKg,
            $"الدفعة {batch.Number}: الزيادة {kg:0.###} كجم تجعل الرصيد أكبر من الكمية الأصلية للدفعة ({batch.OriginalKg:0.###} كجم). سجّل الزيادة الإضافية كرصيد افتتاحي أو وارد جديد.");
        var cost = batch.AvailableKg > 0
            ? decimal.Round(batch.RemainingCost * kg / batch.AvailableKg, 6, MidpointRounding.ToZero)
            : decimal.Round(batch.OriginalCost * kg / batch.OriginalKg, 6, MidpointRounding.ToZero);
        batch.AvailableKg += kg;
        batch.RemainingCost += cost;
        db.Add(new InventoryTransaction { Batch = batch, Document = document, Quantity = kg, Cost = cost });
        return cost;
    }

    // TASK-055: good goods of a sales return go back into the batch they were sold from, at the saved allocation cost.
    public void Restore(InventoryBatch batch, decimal kg, decimal cost, MaterialDocument document)
    {
        Rules.Weight(kg);
        Rules.Require(cost >= 0, "تكلفة الإرجاع غير صحيحة");
        Rules.Require(batch.AvailableKg + kg <= batch.OriginalKg,
            $"الدفعة {batch.Number}: الإرجاع {kg:0.###} كجم يجعل الرصيد أكبر من الكمية الأصلية للدفعة ({batch.OriginalKg:0.###} كجم). راجع تسويات الدفعة.");
        batch.AvailableKg += kg;
        batch.RemainingCost += cost;
        db.Add(new InventoryTransaction { Batch = batch, Document = document, Quantity = kg, Cost = cost });
    }

    // Reverses every original movement of a count/adjustment document. Allowed only while no later movement touched
    // the affected batches (compared on the movement ledger), so the reversal restores the exact KG and cost.
    public async Task ReverseMovements(MaterialDocument document)
    {
        var moves = await db.Set<InventoryTransaction>().Include(x => x.Batch).Where(x => x.DocumentId == document.Id && !x.IsReversal).OrderBy(x => x.Id).ToListAsync();
        foreach (var m in moves)
            Rules.Require(!await db.Set<InventoryTransaction>().AnyAsync(x => x.BatchId == m.BatchId && x.Id > m.Id && x.DocumentId != document.Id),
                $"الدفعة {m.Batch.Number} لها حركات لاحقة لهذا المستند؛ لا يمكن الإلغاء حفاظًا على التكلفة والسجل. سجّل تسوية معاكسة بدلاً من الإلغاء.");
        foreach (var m in moves)
        {
            m.Batch.AvailableKg -= m.Quantity;
            m.Batch.RemainingCost -= m.Cost;
            Rules.Require(m.Batch.AvailableKg >= 0 && m.Batch.RemainingCost >= 0, $"الدفعة {m.Batch.Number}: الإلغاء يجعل الرصيد سالباً");
            db.Add(new InventoryTransaction { Batch = m.Batch, Document = document, Quantity = -m.Quantity, Cost = -m.Cost, IsReversal = true });
        }
    }
}
