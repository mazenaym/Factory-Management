using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-054 receivable / payable aging. Read-only: never changes the stored ledger.
// Open balance of an invoice = net total − non-cancelled payments explicitly linked to it (dated on/before the as-of date).
// If the party's ledger balance is lower than the sum of those open balances, the difference is an on-account credit
// (unlinked payments, cancelled invoices' payments, corrections). It is applied FIFO (oldest due date first) as an
// on-screen suggestion only. A ledger balance above the open invoices (opening balances, manual corrections) is shown as
// "غير مرتبط بفاتورة" and is not aged.
public class AgingService(ApplicationDbContext db)
{
    public static readonly string[] Buckets = ["غير مستحق", "1-30 يوم", "31-60 يوم", "61-90 يوم", "أكثر من 90 يوم"];

    public static int BucketOf(int daysOverdue) => daysOverdue <= 0 ? 0 : daysOverdue <= 30 ? 1 : daysOverdue <= 60 ? 2 : daysOverdue <= 90 ? 3 : 4;

    public async Task<List<AgingPartyRow>> Report(PartyKind kind, DateOnly asOf, int? partyId = null)
    {
        var documentKind = kind == PartyKind.Customer ? DocumentKind.Sale : DocumentKind.Purchase;
        var docs = await db.Documents.AsNoTracking()
            .Where(x => x.Kind == documentKind && x.Status == DocumentStatus.Finalized && x.Date <= asOf && x.PartyId != null && x.Party!.Kind == kind && (partyId == null || x.PartyId == partyId))
            .Select(x => new
            {
                x.Id, x.Number, x.Date, PartyId = x.PartyId!.Value, x.Total,
                Due = db.Set<DocumentCommercialTerms>().Where(t => t.DocumentId == x.Id).Max(t => (DateOnly?)t.DueDate),
                Paid = db.Set<PartyPayment>().Where(p => p.DocumentId == x.Id && !p.Cancelled && p.Date <= asOf).Sum(p => (decimal?)p.Amount) ?? 0
            }).ToListAsync();
        var balances = await db.Set<LedgerEntry>().AsNoTracking().Where(x => x.Party.Kind == kind && x.Date <= asOf && (partyId == null || x.PartyId == partyId))
            .GroupBy(x => x.PartyId).Select(g => new { PartyId = g.Key, Balance = g.Sum(x => x.Amount) }).ToDictionaryAsync(x => x.PartyId, x => x.Balance);
        var ids = docs.Select(x => x.PartyId).Concat(balances.Keys).Distinct().ToList();
        var names = await db.Parties.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Name);
        var result = new List<AgingPartyRow>();
        foreach (var id in ids)
        {
            var rows = docs.Where(x => x.PartyId == id).OrderBy(x => x.Due ?? x.Date).ThenBy(x => x.Date).ThenBy(x => x.Id)
                .Select(x => new AgingDocumentRow
                {
                    DocumentId = x.Id, Number = x.Number, Date = x.Date, DueDate = x.Due ?? x.Date, Total = x.Total,
                    LinkedPaid = Math.Min(x.Paid, x.Total), Open = Math.Max(0, x.Total - x.Paid), DaysOverdue = asOf.DayNumber - (x.Due ?? x.Date).DayNumber
                }).ToList();
            var balance = balances.GetValueOrDefault(id);
            var difference = balance - rows.Sum(x => x.Open);
            var credit = difference < 0 ? -difference : 0;
            foreach (var row in rows)
            {
                var applied = Math.Min(credit, row.Open);
                row.SuggestedCredit = applied;
                row.Open -= applied;
                credit -= applied;
            }
            var party = new AgingPartyRow { PartyId = id, Name = names.GetValueOrDefault(id, ""), Balance = balance, Unlinked = difference > 0 ? difference : 0, UnappliedCredit = credit, Documents = rows };
            foreach (var row in rows.Where(x => x.Open > 0)) party.Buckets[BucketOf(row.DaysOverdue)] += row.Open;
            if (party.Balance != 0 || rows.Any(x => x.Open > 0)) result.Add(party);
        }
        return result.OrderByDescending(x => x.Overdue).ThenBy(x => x.Name).ThenBy(x => x.PartyId).ToList();
    }

    // Dashboard card "متأخرات": open amounts past their due date.
    public async Task<(decimal Customers, decimal Suppliers)> OverdueTotals(DateOnly asOf) =>
        ((await Report(PartyKind.Customer, asOf)).Sum(x => x.Overdue), (await Report(PartyKind.Supplier, asOf)).Sum(x => x.Overdue));
}
