using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class LedgerService(ApplicationDbContext db, PostingService posting)
{
    internal async Task<PartyPayment> Record(RecordPaymentViewModel form, bool cheque = false)
    {
        Rules.Require(form.Amount > 0, "المبلغ يجب أن يكون موجباً");
        Rules.Amount(form.Amount);
        Rules.Require(Enum.IsDefined(form.Method) && (cheque || form.Method != PaymentMethod.Cheque), "سجل الشيك أولاً ثم أكد صرفه");
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == form.PartyId && x.IsActive), "الطرف غير موجود أو غير نشط");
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
            Notes = form.Notes
        };
        db.Add(p);
        db.Add(new LedgerEntry { PartyId = p.PartyId, DocumentId = p.DocumentId, Payment = p, Date = p.Date, Amount = -p.Amount, Description = "سداد / تحصيل " + p.Reference });
        return p;
    }

    public Task<int> Pay(RecordPaymentViewModel form) => posting.Idempotent(form.RequestKey, "PartyPayment", new
    { form.PartyId, form.DocumentId, form.Date, form.Amount, form.Method, form.Reference, form.Notes }, async () =>
    {
        var p = await Record(form);
        await db.SaveChangesAsync();
        return p.Id;
    });
    public Task<int> CancelPayment(int id, string reason) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(reason), "سبب الإلغاء مطلوب");
        var p = await db.Set<PartyPayment>().SingleAsync(x => x.Id == id);
        Rules.Require(!p.Cancelled, "تم إلغاء السداد بالفعل");
        Rules.Require(!await db.Set<Cheque>().AnyAsync(x => x.PaymentId == id), "لا يمكن إلغاء تسوية شيك مصروف من هذه الشاشة");
        p.Cancelled = true;
        db.Add(new LedgerEntry { PartyId = p.PartyId, Payment = p, Date = BusinessClock.Today, Amount = p.Amount, Description = "إلغاء سداد: " + reason });
        return id;
    });
}
