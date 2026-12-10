using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Returns;

namespace PlasticFactoryManagement.Services;

// TASK-055: steps shared by SalesReturnService and PurchaseReturnService. Always runs inside their PostingService call.
internal static class ReturnPosting
{
    // Quantities print with G29 so 5 and 5.000 produce the same fingerprint.
    public static object Fingerprint(CreateReturnViewModel f) => f.RefundApplyFee ? new { Return = FingerprintCore(f), f.RefundApplyFee } : FingerprintCore(f);

    private static object FingerprintCore(CreateReturnViewModel f) => new
    {
        f.OriginalDocumentId, f.Date, f.Reason, ReasonText = (f.ReasonText ?? "").Trim(), Refund = f.RefundAmount.ToString("G29", CultureInfo.InvariantCulture),
        f.RefundMethod, f.RefundCashAccountId,
        Lines = f.Lines.Where(x => x.Quantity > 0).OrderBy(x => x.OriginalLineId)
            .Select(x => new { x.OriginalLineId, Quantity = x.Quantity.ToString("G29", CultureInfo.InvariantCulture), x.Condition, Note = (x.Note ?? "").Trim() })
    };

    // Quantity and value already returned per original line by FINALIZED returns (cancelled returns free their quantity).
    public static async Task<Dictionary<int, (decimal Quantity, decimal Total)>> Returned(ApplicationDbContext db, IEnumerable<int> originalLineIds)
    {
        var ids = originalLineIds.ToList();
        return (await db.Set<DocumentReturnLine>().AsNoTracking()
                .Where(x => ids.Contains(x.OriginalLineId) && x.DocumentLine.Document.Status == DocumentStatus.Finalized)
                .GroupBy(x => x.OriginalLineId).Select(g => new { g.Key, Quantity = g.Sum(x => x.DocumentLine.Quantity), Total = g.Sum(x => x.DocumentLine.Total) }).ToListAsync())
            .ToDictionary(x => x.Key, x => (x.Quantity, x.Total));
    }

    public sealed record Checked(MaterialDocument Original, string ReasonText, List<(MaterialDocumentLine Line, ReturnLineInput Input, decimal Remaining, decimal RemainingTotal)> Lines);

    public static async Task<Checked> Validate(ApplicationDbContext db, PeriodGuard periods, CreateReturnViewModel f, DocumentKind originalKind)
    {
        Rules.Require(Enum.IsDefined(f.Reason), "اختر سبب الإرجاع");
        var text = (f.ReasonText ?? "").Trim();
        Rules.Require(text.Length > 0 && text.Length <= 1000, "اكتب شرح سبب الإرجاع (حتى 1000 حرف)");
        var original = await db.Documents.Include(x => x.Party).Include(x => x.Lines).ThenInclude(x => x.Item).Include(x => x.Lines).ThenInclude(x => x.Allocations)
            .SingleOrDefaultAsync(x => x.Id == f.OriginalDocumentId && x.Kind == originalKind);
        Rules.Require(original != null, originalKind == DocumentKind.Sale ? "فاتورة البيع الأصلية غير موجودة" : "فاتورة الوارد الأصلية غير موجودة");
        Rules.Require(original!.Status == DocumentStatus.Finalized, $"المستند {original.Number} ملغى؛ لا يمكن تسجيل مرتجع على مستند ملغى.");
        Rules.Require(f.Date != default && f.Date >= original.Date, $"تاريخ المرتجع يجب ألا يسبق تاريخ المستند الأصلي ({original.Date:yyyy/MM/dd})");
        Rules.Require(f.Date <= BusinessClock.Today, "تاريخ المرتجع لا يكون في المستقبل");
        await periods.Require(f.Date);
        var inputs = f.Lines.Where(x => x.Quantity > 0).ToList();
        Rules.Require(inputs.Count > 0, "أدخل كمية مرتجعة لبند واحد على الأقل");
        Rules.Require(inputs.Count <= 100 && inputs.Select(x => x.OriginalLineId).Distinct().Count() == inputs.Count, "بنود المرتجع مكررة");
        var returned = await Returned(db, original.Lines.Select(x => x.Id));
        var lines = new List<(MaterialDocumentLine, ReturnLineInput, decimal, decimal)>();
        foreach (var input in inputs)
        {
            var line = original.Lines.SingleOrDefault(x => x.Id == input.OriginalLineId);
            Rules.Require(line != null, "البند لا يخص المستند الأصلي");
            Rules.Weight(input.Quantity);
            Rules.Require(Enum.IsDefined(input.Condition), "اختر حالة البضاعة المرتجعة");
            Rules.Require((input.Note ?? "").Trim().Length <= 500, "ملاحظة البند حتى 500 حرف");
            var done = returned.GetValueOrDefault(line!.Id);
            var remaining = line.Quantity - done.Quantity;
            Rules.Require(input.Quantity <= remaining,
                $"البند «{line.Item.Name}»: المطلوب إرجاع {input.Quantity:0.###} كجم، والمتبقي القابل للإرجاع {remaining:0.###} كجم (الكمية الأصلية {line.Quantity:0.###}، أُرجع سابقاً {done.Quantity:0.###}).");
            lines.Add((line, input, remaining, line.Total - done.Total));
        }
        return new Checked(original, text, lines);
    }

    // Credit value at the original NET line price (discount share included). The last return of a line takes the residual
    // so a fully returned line credits exactly its original net total.
    public static (decimal UnitPrice, decimal Total) Value(MaterialDocumentLine line, decimal quantity, decimal remaining, decimal remainingTotal)
    {
        var unit = decimal.Round(line.Total / line.Quantity, 6, MidpointRounding.AwayFromZero);
        var total = quantity == remaining ? remainingTotal : Math.Min(remainingTotal, Rules.Money(line.Total * quantity / line.Quantity));
        return (unit, total);
    }

    // Optional cash refund: customer refund is money out, supplier refund is money in. Allowed only up to the party's
    // credit balance after the return (an unpaid invoice is simply reduced; nothing to refund).
    public static async Task<CashTransaction?> Refund(ApplicationDbContext db, TreasuryService treasury, CreateReturnViewModel f, MaterialDocument d, bool customer)
    {
        if (f.RefundAmount == 0) return null;
        Rules.Amount(f.RefundAmount);
        Rules.Require(f.RefundAmount <= d.Total, "مبلغ الرد أكبر من قيمة المرتجع");
        Rules.Require(f.RefundMethod is PaymentMethod.Cash or PaymentMethod.BankTransfer or PaymentMethod.VodafoneCash or PaymentMethod.InstaPay, "اختر رد نقدي أو تحويل بنكي أو فودافون كاش أو إنستا باي");
        await db.SaveChangesAsync();
        var balance = await db.Set<LedgerEntry>().Where(x => x.PartyId == d.PartyId).SumAsync(x => x.Amount);
        Rules.Require(f.RefundAmount <= -balance,
            $"لا يوجد رصيد دائن كافٍ للرد: رصيد الحساب بعد المرتجع {balance:0.00} ج.م. يُخصم المرتجع من المستحق أولاً، ويُرد فقط ما زاد عنه.");
        var account = await treasury.Resolve(f.RefundCashAccountId, f.RefundMethod);
        var party = await db.Parties.AsNoTracking().Where(x => x.Id == d.PartyId).Select(x => x.Name).SingleAsync();
        var movement = treasury.Post(account, new CashTransaction
        {
            Date = d.Date, Amount = customer ? -f.RefundAmount : f.RefundAmount, Kind = CashTransactionKind.ReturnRefund,
            Description = (customer ? "رد نقدية لعميل " : "استرداد من مورد ") + party + " — " + d.Number
        });
        db.Add(new LedgerEntry { PartyId = d.PartyId!.Value, Document = d, Date = d.Date, Amount = f.RefundAmount, Description = (customer ? "رد نقدية مرتجع " : "استرداد نقدية مرتجع ") + d.Number });
        await treasury.ApplyFee(account, movement, f.RefundApplyFee); // TASK-059: its own movement, reversed with the refund
        return movement;
    }

    // Cancellation with reason: reversing records only, originals retained. Allowed only while the batches touched by the
    // return have no later movement (the restored or removed stock has not moved since).
    public static async Task<int> Cancel(ApplicationDbContext db, InventoryService stock, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods,
        int id, string? reason, string? version, DocumentKind kind)
    {
        reason = (reason ?? "").Trim();
        Rules.Require(reason.Length > 0 && reason.Length <= 1000, "سبب الإلغاء مطلوب (حتى 1000 حرف)");
        var r = await db.Set<DocumentReturn>().Include(x => x.Document).SingleOrDefaultAsync(x => x.DocumentId == id && x.Document.Kind == kind)
            ?? throw new BusinessException("المرتجع غير موجود");
        RowVersionGuard.Apply(db, r, version);
        var d = r.Document;
        Rules.Require(d.Status == DocumentStatus.Finalized, "المرتجع ملغى بالفعل");
        await periods.RequireOriginal(d.Date, "المرتجع " + d.Number);
        await periods.Require(BusinessClock.Today);
        var moved = await db.Set<InventoryTransaction>().AsNoTracking()
            .Where(m => m.DocumentId == id && !m.IsReversal && db.Set<InventoryTransaction>().Any(x => x.BatchId == m.BatchId && x.Id > m.Id && x.DocumentId != id))
            .Select(m => m.Batch.Number).Distinct().ToListAsync();
        Rules.Require(moved.Count == 0, $"تحركت الدفعة {string.Join("، ", moved)} بعد هذا المرتجع؛ لا يمكن إلغاؤه حفاظاً على التكلفة والسجل.");
        await stock.ReverseMovements(d);
        var entries = await db.Set<LedgerEntry>().Where(x => x.DocumentId == id && x.PaymentId == null).ToListAsync();
        foreach (var e in entries)
            db.Add(new LedgerEntry { PartyId = e.PartyId, Document = d, Date = BusinessClock.Today, Amount = -e.Amount, Description = "إلغاء " + d.Number + ": " + reason });
        if (r.RefundTransactionId is { } refund)
            await treasury.Reverse(await db.Set<CashTransaction>().SingleAsync(x => x.Id == refund), BusinessClock.Today, "إلغاء مرتجع " + d.Number + ": " + reason);
        d.Status = DocumentStatus.Cancelled;
        d.CancellationReason = reason;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new BusinessException(RowVersionGuard.ConflictMessage); }
        await journal.ReverseDocument(d, BusinessClock.Today, reason);
        return id;
    }
}
