using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class CancellationService(ApplicationDbContext db, PostingService posting, JournalPostingService journal, PeriodGuard periods, OrderService orders)
{
    public Task<int> Cancel(int id, string reason) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(reason), "سبب الإلغاء مطلوب");
        var d = await db.Documents.SingleAsync(x => x.Id == id);
        Rules.Require(d.Status == DocumentStatus.Finalized, "المستند ملغى بالفعل");
        // TASK-055: returns are cancelled from their own screens; an original with a live return cannot be cancelled.
        Rules.Require(d.Kind is not (DocumentKind.SaleReturn or DocumentKind.PurchaseReturn), "ألغِ المرتجع من شاشة المرتجعات");
        var activeReturns = await db.Set<DocumentReturn>().Where(x => x.OriginalDocumentId == id && x.Document.Status == DocumentStatus.Finalized).Select(x => x.Document.Number).ToListAsync();
        Rules.Require(activeReturns.Count == 0, $"يوجد مرتجع معتمد على هذا المستند ({string.Join("، ", activeReturns)}). ألغِ المرتجع أولاً أو اترك المستند واستخدم المرتجع.");
        // TASK-052: the document must not sit in a closed period, and the reversal is posted today.
        await periods.RequireOriginal(d.Date, "المستند " + d.Number);
        await periods.Require(BusinessClock.Today);
        var batches = await db.Batches.Where(x => x.DocumentLine.DocumentId == id).ToListAsync();
        foreach (var b in batches)
            Rules.Require(!await db.Set<InventoryTransaction>().AnyAsync(x => x.BatchId == b.Id && x.DocumentId != id
                && !(x.Document.Kind == DocumentKind.PurchaseReturn && x.Document.Status == DocumentStatus.Cancelled)), "استُخدمت كميات من نواتج هذا المستند في حركات لاحقة؛ لا يمكن إلغاؤه حفاظًا على التكلفة والسجل. راجع الحركات التابعة للتصحيح.");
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
        // TASK-056: the cancelled invoice / receipt no longer counts, so the open quantity returns to its order.
        await db.SaveChangesAsync();
        await orders.RefreshForDocument(id);
        return id;
    });
}
