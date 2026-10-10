using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class InventoryService(ApplicationDbContext db, PostingService posting)
{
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
