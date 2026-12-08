using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ChequeService(ApplicationDbContext db, PostingService posting, LedgerService ledger, PeriodGuard periods)
{
    public Task<int> Create(CreateChequeViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(f.Amount > 0 && f.DueDate >= f.Date && !string.IsNullOrWhiteSpace(f.Reference) && !string.IsNullOrWhiteSpace(f.Bank), "أكمل بيانات الشيك وتاريخه");
        Rules.Amount(f.Amount);
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == f.PartyId && x.IsActive), "اختر الطرف");
        db.Add(new Cheque { PartyId = f.PartyId, Amount = f.Amount, IssueDate = f.Date, DueDate = f.DueDate, Number = f.Reference, Bank = f.Bank, Notes = f.Notes });
        return 0;
    });
    public Task<int> ChangeStatus(int id, ChequeStatus status, int? cashAccountId = null) => posting.Atomic(async () =>
    {
        var c = await db.Set<Cheque>().SingleAsync(x => x.Id == id);
        Rules.Require(c.Status == ChequeStatus.Pending && status is ChequeStatus.Cashed or ChequeStatus.Returned or ChequeStatus.Cancelled, "لا يمكن تغيير حالة هذا الشيك");
        if (status == ChequeStatus.Cashed)
        {
            Rules.Require(BusinessClock.Today >= c.IssueDate, "تاريخ إصدار الشيك لم يحن بعد");
            await periods.Require(BusinessClock.Today); // TASK-052: cashing posts money at today's date
        }
        if (status == ChequeStatus.Cashed)
            c.Payment = await ledger.Record(new RecordPaymentViewModel { PartyId = c.PartyId, Date = BusinessClock.Today, Amount = c.Amount, Method = PaymentMethod.Cheque, Reference = c.Number, CashAccountId = cashAccountId }, c);
        c.Status = status;
        return id;
    });
}
