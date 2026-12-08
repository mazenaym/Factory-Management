using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class CustomerService(ApplicationDbContext db, PostingService posting, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Save(EditCustomerViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name), "الاسم مطلوب");
        var kind = PartyKind.Customer;
        var party = f.Id == 0 ? new Party
        {
            Kind = kind
        }

        : await db.Parties.SingleOrDefaultAsync(x => x.Id == f.Id && x.Kind == kind)
            ?? throw new BusinessException("العميل غير موجود. افتح أحدث نسخة من السجل.");
        if (f.Id == 0)
        {
            db.Add(party);
            Rules.Amount(f.OpeningBalance);
            if (f.OpeningBalance != 0) await periods.Require(f.StartDate); // TASK-052
            if (f.OpeningBalance != 0)
                db.Add(new LedgerEntry { Party = party, Date = f.StartDate, Amount = f.OpeningBalance, Description = "رصيد افتتاحي" });
        }

        if (f.Id != 0)
            RowVersionGuard.Apply(db, party, f.OriginalRowVersion);
        party.Name = f.Name;
        party.Phone = f.Phone;
        party.Address = f.Address;
        party.Notes = f.Notes;
        party.IsActive = f.IsActive;
        await db.SaveChangesAsync();
        if (f.Id == 0) await journal.PostPartyOpening(party, f.OpeningBalance, f.StartDate);
        return party.Id;
    });
}
