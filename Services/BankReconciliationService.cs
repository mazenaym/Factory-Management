using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// Bank reconciliation: marks bank movements as cleared against a bank statement.
// Cleared balance = all movements cleared by finalized reconciliations of the account + those cleared by this draft.
// A finalized reconciliation locks its movements; a later reversal of a locked movement is a new, uncleared movement.
public class BankReconciliationService(ApplicationDbContext db, PostingService posting, IHttpContextAccessor accessor)
{
    public Task<List<BankReconciliation>> History(int? accountId) => db.Set<BankReconciliation>().AsNoTracking().Include(x => x.CashAccount)
        .Where(x => accountId == null || x.CashAccountId == accountId).OrderByDescending(x => x.StatementDate).ThenByDescending(x => x.Id).Take(200).ToListAsync();

    public Task<int> Start(StartReconciliationViewModel f) => posting.Atomic(async () =>
    {
        var account = await db.Set<CashAccount>().SingleOrDefaultAsync(x => x.Id == f.CashAccountId);
        Rules.Require(account != null && account.Type == CashAccountType.Bank && account.IsActive, "التسوية البنكية لحساب بنكي نشط فقط");
        Rules.Require(f.StatementDate != default && f.StatementDate <= BusinessClock.Today, "تاريخ كشف البنك غير صحيح");
        Rules.Require(Math.Abs(f.StatementEndingBalance) <= 999999999 && Rules.Money(f.StatementEndingBalance) == f.StatementEndingBalance, "رصيد الكشف غير صحيح (منزلتان عشريتان)");
        Rules.Require((f.Notes ?? "").Length <= 2000, "الملاحظات حتى ٢٠٠٠ حرف");
        Rules.Require(!await db.Set<BankReconciliation>().AnyAsync(x => x.CashAccountId == f.CashAccountId && x.Status == ReconciliationStatus.Draft), "توجد مسودة تسوية مفتوحة لهذا الحساب. أكملها أو احذفها أولاً.");
        var last = await db.Set<BankReconciliation>().Where(x => x.CashAccountId == f.CashAccountId && x.Status == ReconciliationStatus.Finalized).MaxAsync(x => (DateOnly?)x.StatementDate);
        Rules.Require(last == null || f.StatementDate > last, $"تاريخ الكشف يجب أن يكون بعد آخر تسوية معتمدة ({last:yyyy-MM-dd})");
        var r = new BankReconciliation { CashAccountId = account!.Id, StatementDate = f.StatementDate, StatementEndingBalance = f.StatementEndingBalance, Notes = (f.Notes ?? "").Trim() };
        db.Add(r);
        await db.SaveChangesAsync();
        return r.Id;
    });

    public async Task<ReconciliationViewModel?> Get(int id)
    {
        var r = await db.Set<BankReconciliation>().AsNoTracking().Include(x => x.CashAccount).SingleOrDefaultAsync(x => x.Id == id);
        if (r == null) return null;
        var finalized = db.Set<BankReconciliation>().Where(x => x.CashAccountId == r.CashAccountId && x.Status == ReconciliationStatus.Finalized).Select(x => x.Id);
        var account = db.Set<CashTransaction>().Where(x => x.CashAccountId == r.CashAccountId);
        var model = new ReconciliationViewModel
        {
            Reconciliation = r,
            BookBalance = await account.Where(x => x.Date <= r.StatementDate).SumAsync(x => x.Amount),
            ClearedBalance = r.Status == ReconciliationStatus.Finalized
                ? await account.Where(x => x.ReconciliationId != null && db.Set<BankReconciliation>().Any(b => b.Id == x.ReconciliationId && b.Status == ReconciliationStatus.Finalized && b.StatementDate <= r.StatementDate)).SumAsync(x => x.Amount)
                : await account.Where(x => x.ReconciliationId == r.Id || finalized.Contains(x.ReconciliationId!.Value)).SumAsync(x => x.Amount)
        };
        // Items: this reconciliation's cleared movements plus (for a draft) every uncleared movement up to the statement date.
        var items = await account.AsNoTracking().Where(x => x.ReconciliationId == r.Id || (r.Status == ReconciliationStatus.Draft && x.ReconciliationId == null && x.Date <= r.StatementDate))
            .OrderBy(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Date, x.Kind, x.Description, x.Amount, x.ReconciliationId, x.ReversalOfTransactionId,
                x.PaymentId, PartyId = x.Payment != null ? x.Payment.PartyId : (int?)null, PartyKind = x.Payment != null ? x.Payment.Party.Kind : (PartyKind?)null,
                x.ExpenseId, x.PayrollId, x.WorkerAdvanceId, x.TransferId, x.ChequeId,
                ReversedBy = db.Set<CashTransaction>().Where(v => v.ReversalOfTransactionId == x.Id).Select(v => (int?)v.Id).FirstOrDefault()
            }).ToListAsync();
        foreach (var x in items)
            model.Items.Add(new ReconciliationItem(x.Id, x.Date, x.Kind, x.Description, x.Amount, x.ReconciliationId == r.Id, r.Status == ReconciliationStatus.Finalized,
                x.ReversalOfTransactionId ?? x.ReversedBy, TreasuryService.Source(x.PaymentId, x.PartyId, x.PartyKind, x.ExpenseId, x.PayrollId, x.WorkerAdvanceId, x.TransferId, x.ChequeId).Url));
        return model;
    }

    private async Task<BankReconciliation> Draft(int id)
    {
        var r = await db.Set<BankReconciliation>().SingleAsync(x => x.Id == id);
        Rules.Require(r.Status == ReconciliationStatus.Draft, "التسوية معتمدة ومقفلة؛ لا يمكن تعديل البنود المسواة");
        return r;
    }

    private async Task<CashTransaction> Movement(BankReconciliation r, int transactionId)
    {
        var t = await db.Set<CashTransaction>().SingleOrDefaultAsync(x => x.Id == transactionId);
        Rules.Require(t != null && t.CashAccountId == r.CashAccountId, "الحركة لا تخص هذا الحساب");
        return t!;
    }

    private static void Clear(BankReconciliation r, CashTransaction t)
    {
        Rules.Require(t.Date <= r.StatementDate, "لا يمكن تسوية حركة بعد تاريخ كشف البنك");
        Rules.Require(t.ReconciliationId == null || t.ReconciliationId == r.Id, "الحركة مسواة في تسوية أخرى");
        t.ReconciliationId = r.Id;
    }

    public Task<int> SetCleared(int id, int transactionId, bool cleared) => posting.Atomic(async () =>
    {
        var r = await Draft(id);
        var t = await Movement(r, transactionId);
        if (cleared) Clear(r, t);
        else
        {
            Rules.Require(t.ReconciliationId == r.Id, "الحركة ليست ضمن هذه التسوية أو مقفلة في تسوية معتمدة");
            t.ReconciliationId = null;
        }
        db.Entry(r).Property(x => x.UpdatedAt).IsModified = true;
        return id;
    });

    // A movement and its reversal net to zero; clearing them together is the explicit handling for cancelled items
    // that never reached the bank. Items that did reach the bank are cleared one by one instead.
    public Task<int> ClearPair(int id, int transactionId) => posting.Atomic(async () =>
    {
        var r = await Draft(id);
        var t = await Movement(r, transactionId);
        var other = t.ReversalOfTransactionId != null
            ? await db.Set<CashTransaction>().SingleAsync(x => x.Id == t.ReversalOfTransactionId)
            : await db.Set<CashTransaction>().SingleOrDefaultAsync(x => x.ReversalOfTransactionId == t.Id);
        Rules.Require(other != null, "هذه الحركة ليست ملغاة أو معكوسة");
        Clear(r, t);
        Clear(r, other!);
        db.Entry(r).Property(x => x.UpdatedAt).IsModified = true;
        return id;
    });

    public Task<int> Finalize(int id, string? reason) => posting.Atomic(async () =>
    {
        var r = await Draft(id);
        var model = await Get(id);
        var difference = model!.Difference;
        Rules.Require(difference == 0 || (!string.IsNullOrWhiteSpace(reason) && reason.Length <= 1000), "يوجد فرق بين رصيد الكشف والرصيد المسوى. سجل سبب الاعتماد بالفرق (حتى ١٠٠٠ حرف) أو راجع البنود.");
        r.Status = ReconciliationStatus.Finalized;
        r.FinalDifference = difference;
        r.DifferenceReason = difference == 0 ? "" : reason!.Trim();
        r.FinalizedAt = DateTime.UtcNow;
        r.FinalizedBy = accessor.HttpContext?.User.Identity?.Name ?? "system";
        return id;
    });

    // Drafts are working papers, not postings: discarding one only releases its marks.
    public Task<int> Discard(int id) => posting.Atomic(async () =>
    {
        var r = await Draft(id);
        foreach (var t in await db.Set<CashTransaction>().Where(x => x.ReconciliationId == id).ToListAsync())
            t.ReconciliationId = null;
        await db.SaveChangesAsync();
        db.Remove(r);
        return r.CashAccountId;
    });
}
