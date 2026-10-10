using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class CancellationService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Cancel(int id, string reason) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(reason), "سبب الإلغاء مطلوب");
        var d = await db.Documents.SingleAsync(x => x.Id == id);
        Rules.Require(d.Status == DocumentStatus.Finalized, "المستند ملغى بالفعل");
        var batches = await db.Batches.Where(x => x.DocumentLine.DocumentId == id).ToListAsync();
        foreach (var b in batches)
            Rules.Require(!await db.Set<InventoryTransaction>().AnyAsync(x => x.BatchId == b.Id && x.DocumentId != id), "للعملية حركات لاحقة؛ لا يمكن إلغاؤها");
        var moves = await db.Set<InventoryTransaction>().Include(x => x.Batch).Where(x => x.DocumentId == id && !x.IsReversal).ToListAsync();
        foreach (var m in moves)
        {
            m.Batch.AvailableKg -= m.Quantity;
            m.Batch.RemainingCost -= m.Cost;
            db.Add(new InventoryTransaction { Batch = m.Batch, Document = d, Quantity = -m.Quantity, Cost = -m.Cost, IsReversal = true });
        }

        var entries = await db.Set<LedgerEntry>().Where(x => x.DocumentId == id && x.PaymentId == null).ToListAsync();
        foreach (var e in entries)
            db.Add(new LedgerEntry { PartyId = e.PartyId, Document = d, Date = BusinessClock.Today, Amount = -e.Amount, Description = "إلغاء " + d.Number + ": " + reason });
        d.Status = DocumentStatus.Cancelled;
        d.CancellationReason = reason;
        return id;
    });
}
