using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class CancellationService(ApplicationDbContext db, PostingService posting, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Cancel(int id, string reason) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(reason), "سبب الإلغاء مطلوب");
        var d = await db.Documents.SingleAsync(x => x.Id == id);
        Rules.Require(d.Status == DocumentStatus.Finalized, "المستند ملغى بالفعل");
        // TASK-052: the document must not sit in a closed period, and the reversal is posted today.
        await periods.RequireOriginal(d.Date, "المستند " + d.Number);
        await periods.Require(BusinessClock.Today);
        var batches = await db.Batches.Where(x => x.DocumentLine.DocumentId == id).ToListAsync();
        foreach (var b in batches)
            Rules.Require(!await db.Set<InventoryTransaction>().AnyAsync(x => x.BatchId == b.Id && x.DocumentId != id), "استُخدمت كميات من نواتج هذا المستند في حركات لاحقة؛ لا يمكن إلغاؤه حفاظًا على التكلفة والسجل. راجع الحركات التابعة للتصحيح.");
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
        await journal.ReverseDocument(d, BusinessClock.Today, reason);
        return id;
    });
}
