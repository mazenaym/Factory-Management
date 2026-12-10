using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// TASK-059: the central movements screen ("حركة الخزينة") and the coverage audit that proves every money event has exactly
// one live treasury movement. Read-only: nothing here posts.
public class TreasuryReportService(ApplicationDbContext db)
{
    private IQueryable<CashTransaction> Filtered(MovementFilter f)
    {
        IQueryable<CashTransaction> q = db.Set<CashTransaction>().AsNoTracking();
        if (f.From.HasValue) q = q.Where(x => x.Date >= f.From);
        if (f.To.HasValue) q = q.Where(x => x.Date <= f.To);
        if (f.AccountId.HasValue) q = q.Where(x => x.CashAccountId == f.AccountId);
        if (f.Type.HasValue) q = q.Where(x => x.CashAccount.Type == f.Type);
        if (f.Direction == "in") q = q.Where(x => x.Amount > 0);
        else if (f.Direction == "out") q = q.Where(x => x.Amount < 0);
        if (f.Kind.HasValue) q = q.Where(x => x.Kind == f.Kind);
        if (f.PartyId.HasValue) q = q.Where(x => x.Payment != null && x.Payment.PartyId == f.PartyId);
        if (f.MinAmount.HasValue) q = q.Where(x => Math.Abs(x.Amount) >= f.MinAmount);
        if (f.MaxAmount.HasValue) q = q.Where(x => Math.Abs(x.Amount) <= f.MaxAmount);
        var text = (f.Q ?? "").Trim();
        if (text.Length > 0)
            q = q.Where(x => x.Description.Contains(text) || (x.Payment != null && (x.Payment.Reference.Contains(text) || x.Payment.Notes.Contains(text)))
                || (x.Expense != null && x.Expense.Reference.Contains(text)) || (x.Cheque != null && x.Cheque.Number.Contains(text)));
        if (f.Method is { } m)
        {
            // The payment method of a movement comes from its source (payment / expense / cheque); movements without one (openings,
            // transfers, refunds, payroll, advances) are classified by the type of their account.
            if (m == PaymentMethod.Cheque) q = q.Where(x => x.ChequeId != null);
            else if (m == PaymentMethod.Other) q = q.Where(x => x.ChequeId == null && ((x.Payment != null && x.Payment.Method == m) || (x.Expense != null && x.Expense.Method == m)));
            else
            {
                var type = TreasuryService.TypeFor(m)!.Value;
                q = q.Where(x => x.ChequeId == null && ((x.PaymentId != null && x.Payment!.Method == m) || (x.ExpenseId != null && x.Expense!.Method == m)
                    || (x.PaymentId == null && x.ExpenseId == null && x.CashAccount.Type == type)));
            }
        }
        return q;
    }

    public async Task<MovementsViewModel> Movements(MovementFilter f, bool allRows = false)
    {
        var q = Filtered(f);
        var model = new MovementsViewModel { Filter = f };
        model.TotalRows = await q.CountAsync();
        model.TotalIn = await q.Where(x => x.Amount > 0).SumAsync(x => x.Amount);
        model.TotalOut = -await q.Where(x => x.Amount < 0).SumAsync(x => x.Amount);
        model.ByType = (await q.GroupBy(x => x.CashAccount.Type).Select(g => new { g.Key, In = g.Where(x => x.Amount > 0).Sum(x => x.Amount), Out = -g.Where(x => x.Amount < 0).Sum(x => x.Amount), Count = g.Count() }).ToListAsync())
            .OrderBy(x => x.Key).Select(x => new MovementTypeTotal(x.Key, x.In, x.Out, x.Count)).ToList();
        var page = q.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        var paged = allRows ? page.Take(ExportService.Cap + 1) : page.Skip((model.Page - 1) * MovementsViewModel.PageSize).Take(MovementsViewModel.PageSize);
        var rows = await paged.Select(x => new
        {
            x.Id, x.Date, x.CashAccountId, Account = x.CashAccount.Name, AccountType = x.CashAccount.Type, x.Kind, x.Description, x.Amount,
            x.PaymentId, x.ExpenseId, x.PayrollId, x.WorkerAdvanceId, x.TransferId, x.ChequeId,
            PayMethod = x.Payment != null ? (PaymentMethod?)x.Payment.Method : null, ExpMethod = x.Expense != null ? (PaymentMethod?)x.Expense.Method : null,
            PartyId = x.Payment != null ? (int?)x.Payment.PartyId : null, PartyName = x.Payment != null ? x.Payment.Party.Name : null, PartyKind = x.Payment != null ? (PartyKind?)x.Payment.Party.Kind : null,
            Reversed = db.Set<CashTransaction>().Any(r => r.ReversalOfTransactionId == x.Id),
            ReturnDoc = db.Set<DocumentReturn>().Where(r => r.RefundTransactionId == x.Id || (x.ReversalOfTransactionId != null && r.RefundTransactionId == x.ReversalOfTransactionId))
                .Select(r => new { r.DocumentId, r.Document.Kind }).FirstOrDefault()
        }).ToListAsync();
        model.Rows = rows.Select(r =>
        {
            var (url, label) = TreasuryService.Source(r.PaymentId, r.PartyId, r.PartyKind, r.ExpenseId, r.PayrollId, r.WorkerAdvanceId, r.TransferId, r.ChequeId);
            if (url == null && r.ReturnDoc != null) (url, label) = ($"/{(r.ReturnDoc.Kind == DocumentKind.SaleReturn ? "SalesReturns" : "PurchaseReturns")}/Details/{r.ReturnDoc.DocumentId}", "مرتجع");
            var method = r.ChequeId != null ? PaymentMethod.Cheque : r.PayMethod ?? r.ExpMethod ?? TreasuryService.MethodFor(r.AccountType);
            return new MovementRow(r.Id, r.Date, r.CashAccountId, r.Account, r.AccountType, r.Kind, method, r.Description, r.PartyName ?? "", r.Amount > 0 ? r.Amount : 0, r.Amount < 0 ? -r.Amount : 0, r.Reversed, url, label);
        }).ToList();
        model.Accounts = await db.Set<CashAccount>().AsNoTracking().OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync();
        model.Parties = await db.Parties.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        return model;
    }

    // ------------------------------------------------------------------ coverage audit

    private sealed record Live(int Id, CashTransactionKind Kind, decimal Amount, int CashAccountId, int? PaymentId, int? ExpenseId, int? PayrollId, int? WorkerAdvanceId, int? TransferId, int? ChequeId, int? ParentId);

    // A money event is covered when it has exactly one live (not reversed) primary movement on its account for its amount; a cancelled
    // one has none. Fee movements belong to their parent and are checked separately. An empty list means the treasury is complete.
    public async Task<CoverageReport> Coverage()
    {
        var report = new CoverageReport();
        void Fail(string text) => report.Violations.Add(text);
        var reversed = (await db.Set<CashTransaction>().Where(x => x.ReversalOfTransactionId != null).Select(x => x.ReversalOfTransactionId!.Value).ToListAsync()).ToHashSet();
        var all = await db.Set<CashTransaction>().AsNoTracking().Select(x => new Live(x.Id, x.Kind, x.Amount, x.CashAccountId, x.PaymentId, x.ExpenseId, x.PayrollId, x.WorkerAdvanceId, x.TransferId, x.ChequeId, x.ParentTransactionId)).ToListAsync();
        var live = all.Where(x => x.Kind != CashTransactionKind.Reversal && !reversed.Contains(x.Id)).ToList();
        var primary = live.Where(x => x.Kind != CashTransactionKind.Fee).ToList();
        var byPayment = primary.Where(x => x.PaymentId != null).ToLookup(x => x.PaymentId!.Value);
        var byExpense = primary.Where(x => x.ExpenseId != null).ToLookup(x => x.ExpenseId!.Value);
        var byPayroll = primary.Where(x => x.PayrollId != null).ToLookup(x => x.PayrollId!.Value);
        var byAdvance = primary.Where(x => x.WorkerAdvanceId != null).ToLookup(x => x.WorkerAdvanceId!.Value);
        var byTransfer = primary.Where(x => x.TransferId != null).ToLookup(x => x.TransferId!.Value);

        void Check(string what, int id, ILookup<int, Live> lookup, bool shouldBeLive, decimal? signedAmount, int? accountId)
        {
            var rows = lookup[id].ToList();
            if (!shouldBeLive) { if (rows.Count != 0) Fail($"{what} #{id} ملغى لكن له حركة خزنة فعالة"); return; }
            if (rows.Count != 1) { Fail($"{what} #{id} له {rows.Count} حركة خزنة فعالة (المطلوب حركة واحدة)"); return; }
            if (signedAmount != null && Math.Abs(rows[0].Amount) != Math.Abs(signedAmount.Value)) Fail($"{what} #{id}: مبلغ حركة الخزنة {rows[0].Amount} لا يساوي {signedAmount}");
            if (accountId != null && rows[0].CashAccountId != accountId) Fail($"{what} #{id}: حساب الحركة غير حساب العملية");
        }

        foreach (var p in await db.Set<PartyPayment>().AsNoTracking().Select(x => new { x.Id, x.Cancelled, x.Amount, x.CashAccountId }).ToListAsync())
            Check("سداد / تحصيل", p.Id, byPayment, !p.Cancelled, p.Amount, p.CashAccountId);
        foreach (var e in await db.Set<Expense>().AsNoTracking().Select(x => new { x.Id, Cancelled = x.Correction != null, x.Amount, x.PaidFromAccountId }).ToListAsync())
            Check("مصروف", e.Id, byExpense, !e.Cancelled, e.Amount, e.PaidFromAccountId);
        foreach (var a in await db.Set<WorkerAdvance>().AsNoTracking().Select(x => new { x.Id, Cancelled = x.Correction != null, x.Amount, x.PaidFromAccountId }).ToListAsync())
            Check("سلفة", a.Id, byAdvance, !a.Cancelled, a.Amount, a.PaidFromAccountId);
        foreach (var p in await db.Set<Payroll>().AsNoTracking().Select(x => new { x.Id, x.Status, Net = x.Lines.Sum(l => l.Net), x.PaidFromAccountId }).ToListAsync())
            if (p.Status == PayrollStatus.Paid && p.Net == 0) { if (byPayroll[p.Id].Any()) Fail($"كشف أجور #{p.Id} صافيه صفر وله حركة"); }
            else Check("كشف أجور", p.Id, byPayroll, p.Status == PayrollStatus.Paid, p.Net, p.PaidFromAccountId);
        foreach (var t in await db.Set<CashTransfer>().AsNoTracking().Select(x => new { x.Id, x.Cancelled, x.Amount, x.FromAccountId, x.ToAccountId }).ToListAsync())
        {
            var legs = byTransfer[t.Id].ToList();
            if (t.Cancelled) { if (legs.Count != 0) Fail($"تحويل #{t.Id} ملغى لكن له حركات فعالة"); }
            else if (legs.Count != 2 || legs.Count(x => x.Amount == -t.Amount && x.CashAccountId == t.FromAccountId) != 1 || legs.Count(x => x.Amount == t.Amount && x.CashAccountId == t.ToAccountId) != 1)
                Fail($"تحويل #{t.Id} لا يملك حركة صادرة وحركة واردة صحيحتين");
        }
        var refunds = await db.Set<DocumentReturn>().AsNoTracking().Where(x => x.RefundAmount > 0).Select(x => new { x.DocumentId, x.RefundAmount, x.RefundTransactionId, Cancelled = x.Document.Status == DocumentStatus.Cancelled }).ToListAsync();
        foreach (var r in refunds)
        {
            var movement = r.RefundTransactionId == null ? null : primary.SingleOrDefault(x => x.Id == r.RefundTransactionId);
            if (r.Cancelled) { if (movement != null) Fail($"مرتجع #{r.DocumentId} ملغى لكن رد النقدية ما زال فعالاً"); }
            else if (movement == null || Math.Abs(movement.Amount) != r.RefundAmount) Fail($"مرتجع #{r.DocumentId} له رد نقدية بلا حركة خزنة مطابقة");
        }
        // Cheques: only a cashed cheque has money, through its payment; pending / returned / cancelled never do.
        foreach (var c in await db.Set<Cheque>().AsNoTracking().Select(x => new { x.Id, x.Status, x.PaymentId }).ToListAsync())
        {
            var has = primary.Any(x => x.ChequeId == c.Id);
            if (c.Status == ChequeStatus.Cashed && (c.PaymentId == null || primary.Count(x => x.ChequeId == c.Id) != 1)) Fail($"شيك #{c.Id} مصروف بلا حركة خزنة واحدة");
            if (c.Status != ChequeStatus.Cashed && has) Fail($"شيك #{c.Id} غير مصروف لكن له حركة خزنة");
        }
        // Every live movement belongs to exactly one source of the matching kind (no orphans).
        var refundIds = refunds.Where(x => x.RefundTransactionId != null).Select(x => x.RefundTransactionId!.Value).ToHashSet();
        foreach (var m in primary)
        {
            var ok = m.Kind switch
            {
                CashTransactionKind.CustomerReceipt or CashTransactionKind.SupplierPayment or CashTransactionKind.ChequeCashed => m.PaymentId != null,
                CashTransactionKind.ExpensePayment => m.ExpenseId != null,
                CashTransactionKind.SalaryPayment => m.PayrollId != null,
                CashTransactionKind.AdvancePayment => m.WorkerAdvanceId != null,
                CashTransactionKind.TransferIn or CashTransactionKind.TransferOut => m.TransferId != null,
                CashTransactionKind.ReturnRefund => refundIds.Contains(m.Id),
                _ => true
            };
            if (!ok) Fail($"حركة خزنة #{m.Id} ({m.Kind}) بلا مصدر");
        }
        foreach (var fee in live.Where(x => x.Kind == CashTransactionKind.Fee))
            if (fee.ParentId == null || !primary.Any(x => x.Id == fee.ParentId)) Fail($"رسوم #{fee.Id} بلا حركة أصلية فعالة");
        foreach (var a in await db.Set<CashAccount>().AsNoTracking().Select(x => new { x.Id, x.Name, x.CurrentBalance }).ToListAsync())
            if (a.CurrentBalance != all.Where(x => x.CashAccountId == a.Id).Sum(x => x.Amount)) Fail($"رصيد {a.Name} لا يساوي مجموع حركاته");
        return report;
    }
}
