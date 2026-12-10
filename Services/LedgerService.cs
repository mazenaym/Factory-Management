using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class LedgerService(ApplicationDbContext db, PostingService posting, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    internal async Task<PartyPayment> Record(RecordPaymentViewModel form, Cheque? cheque = null)
    {
        Rules.Require(form.Amount > 0, "المبلغ يجب أن يكون موجباً");
        await periods.Require(form.Date); // TASK-052: direct payments, payments at invoice time and cheque cashing
        Rules.Amount(form.Amount);
        Rules.Require(Enum.IsDefined(form.Method) && (cheque != null || form.Method != PaymentMethod.Cheque), "سجل الشيك أولاً ثم أكد صرفه");
        var party = await db.Parties.SingleOrDefaultAsync(x => x.Id == form.PartyId && x.IsActive);
        Rules.Require(party != null, "الطرف غير موجود أو غير نشط");
        var account = await treasury.Resolve(form.CashAccountId, form.Method);
        if (form.DocumentId.HasValue)
            Rules.Require(await db.Documents.AnyAsync(x => x.Id == form.DocumentId && x.PartyId == form.PartyId && x.Status == DocumentStatus.Finalized && x.Date <= form.Date), "المستند غير صالح لهذه الدفعة");
        var p = new PartyPayment
        {
            RequestKey = form.RequestKey,
            PartyId = form.PartyId,
            DocumentId = form.DocumentId,
            Date = form.Date,
            Amount = form.Amount,
            Method = form.Method,
            Reference = form.Reference,
            Notes = form.Notes,
            CashAccountId = account.Id
        };
        db.Add(p);
        // Customer money comes in; money paid to a supplier goes out. Exactly one movement per payment.
        var incoming = party!.Kind == PartyKind.Customer;
        var movement = treasury.Post(account, new CashTransaction
        {
            Date = p.Date, Amount = incoming ? p.Amount : -p.Amount, Payment = p, Cheque = cheque,
            Kind = cheque != null ? CashTransactionKind.ChequeCashed : incoming ? CashTransactionKind.CustomerReceipt : CashTransactionKind.SupplierPayment,
            Description = (cheque != null ? "صرف شيك " + cheque.Number + " — " : incoming ? "تحصيل من " : "سداد إلى ") + party.Name + (string.IsNullOrWhiteSpace(p.Reference) || cheque != null ? "" : " — " + p.Reference)
        });
        db.Add(new LedgerEntry { PartyId = p.PartyId, DocumentId = p.DocumentId, Payment = p, Date = p.Date, Amount = -p.Amount, Description = "سداد / تحصيل " + p.Reference });
        await journal.PostPayment(p, party, cheque);
        await treasury.ApplyFee(account, movement, form.ApplyFee); // TASK-059: optional service fee, its own movement + GL entry
        return p;
    }

    // The account joins the fingerprint only when chosen, so pre-treasury requests replay unchanged.
    public Task<int> Pay(RecordPaymentViewModel form)
    {
        object payload = form.CashAccountId == null
            ? new { form.PartyId, form.DocumentId, form.Date, form.Amount, form.Method, form.Reference, form.Notes }
            : new { form.PartyId, form.DocumentId, form.Date, form.Amount, form.Method, form.Reference, form.Notes, form.CashAccountId };
        if (form.ApplyFee) payload = new { Payment = payload, form.ApplyFee };
        return posting.Idempotent(form.RequestKey, "PartyPayment", payload, async () =>
        {
            var p = await Record(form);
            await db.SaveChangesAsync();
            return p.Id;
        });
    }
    public Task<int> CancelPayment(int id, string reason) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(reason), "سبب الإلغاء مطلوب");
        var p = await db.Set<PartyPayment>().SingleAsync(x => x.Id == id);
        Rules.Require(!p.Cancelled, "تم إلغاء السداد بالفعل");
        await periods.RequireOriginal(p.Date, "السداد / التحصيل");
        await periods.Require(BusinessClock.Today);
        Rules.Require(!await db.Set<Cheque>().AnyAsync(x => x.PaymentId == id), "لا يمكن إلغاء تسوية شيك مصروف من هذه الشاشة");
        p.Cancelled = true;
        await treasury.ReverseSource(db.Set<CashTransaction>().Where(x => x.PaymentId == id), BusinessClock.Today, "إلغاء سداد: " + reason);
        db.Add(new LedgerEntry { PartyId = p.PartyId, Payment = p, Date = BusinessClock.Today, Amount = p.Amount, Description = "إلغاء سداد: " + reason });
        await journal.ReversePayment(p, BusinessClock.Today, reason);
        return id;
    });
}
