using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ChequeService(ApplicationDbContext db, PostingService posting, LedgerService ledger, PeriodGuard periods)
{
    // Direction follows the party: a customer's cheque is received (incoming), a supplier's cheque is issued (outgoing).
    public static bool IsIncoming(PartyKind kind) => kind == PartyKind.Customer;

    public Task<int> Create(CreateChequeViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(f.Amount > 0 && f.DueDate >= f.Date && !string.IsNullOrWhiteSpace(f.Reference) && !string.IsNullOrWhiteSpace(f.Bank), "أكمل بيانات الشيك وتاريخه");
        Rules.Amount(f.Amount);
        Rules.Require(await db.Parties.AnyAsync(x => x.Id == f.PartyId && x.IsActive), "اختر الطرف");
        db.Add(new Cheque { PartyId = f.PartyId, Amount = f.Amount, IssueDate = f.Date, DueDate = f.DueDate, Number = f.Reference, Bank = f.Bank, Notes = f.Notes });
        return 0;
    });
    // Pending -> Cashed (into / out of a chosen Cash or Bank account, on a chosen date, with an optional service fee), Returned or Cancelled.
    // Only cashing moves money; the movement description carries the cheque number (see LedgerService.Record).
    public Task<int> ChangeStatus(int id, ChequeStatus status, int? cashAccountId = null, DateOnly? cashDate = null, bool applyFee = false) => posting.Atomic(async () =>
    {
        var c = await db.Set<Cheque>().Include(x => x.Party).SingleAsync(x => x.Id == id);
        var date = cashDate ?? BusinessClock.Today;
        Rules.Require(c.Status == ChequeStatus.Pending && status is ChequeStatus.Cashed or ChequeStatus.Returned or ChequeStatus.Cancelled, "لا يمكن تغيير حالة هذا الشيك");
        if (status == ChequeStatus.Cashed)
        {
            Rules.Require(date <= BusinessClock.Today, "تاريخ الصرف لا يكون في المستقبل");
            Rules.Require(date >= c.IssueDate, "تاريخ صرف الشيك لا يسبق تاريخ إصداره");
            await periods.Require(date); // TASK-052: cashing posts money at the cashing date
        }
        else
            Rules.Require(!applyFee, "الرسوم تُطبق عند الصرف فقط");
        if (status == ChequeStatus.Cashed)
            c.Payment = await ledger.Record(new RecordPaymentViewModel { PartyId = c.PartyId, Date = date, Amount = c.Amount, Method = PaymentMethod.Cheque, Reference = c.Number, CashAccountId = cashAccountId, ApplyFee = applyFee }, c);
        c.Status = status;
        return id;
    });

    // Saturday-start week (Egyptian business week) containing the date.
    internal static DateOnly WeekStart(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 1) % 7));

    // The cheque portfolio: every filter applies to ALL cheques; totals cover all matching rows, only the table is paged.
    public async Task<ChequePortfolioViewModel> Portfolio(ChequeFilter f, TreasuryService treasury)
    {
        var today = BusinessClock.Today;
        IQueryable<Cheque> q = db.Set<Cheque>().AsNoTracking();
        if (f.Direction == "in") q = q.Where(x => x.Party.Kind == PartyKind.Customer);
        else if (f.Direction == "out") q = q.Where(x => x.Party.Kind != PartyKind.Customer);
        if (f.From.HasValue) q = q.Where(x => x.DueDate >= f.From);
        if (f.To.HasValue) q = q.Where(x => x.DueDate <= f.To);
        if (f.PartyId.HasValue) q = q.Where(x => x.PartyId == f.PartyId);
        var text = (f.Q ?? "").Trim();
        if (text.Length > 0) q = q.Where(x => x.Number.Contains(text) || x.Bank.Contains(text) || x.Party.Name.Contains(text) || x.Notes.Contains(text));
        var all = await q.Select(x => new { x.Id, x.Number, x.Bank, x.PartyId, PartyName = x.Party.Name, Incoming = x.Party.Kind == PartyKind.Customer, x.Amount, x.IssueDate, x.DueDate, x.Status, x.PaymentId, x.Notes }).ToListAsync();
        var model = new ChequePortfolioViewModel { Filter = f, Exposure = await treasury.ChequeExposure() };
        model.ByStatus = Enum.GetValues<ChequeStatus>().Select(s => new ChequeStatusTotal(s, all.Count(x => x.Status == s),
            all.Where(x => x.Status == s && x.Incoming).Sum(x => x.Amount), all.Where(x => x.Status == s && !x.Incoming).Sum(x => x.Amount))).ToList();
        var pending = all.Where(x => x.Status == ChequeStatus.Pending).ToList();
        var overdue = pending.Where(x => x.DueDate < today).ToList();
        if (overdue.Count > 0) model.ByWeek.Add(new("متأخر", overdue.Count, overdue.Where(x => x.Incoming).Sum(x => x.Amount), overdue.Where(x => !x.Incoming).Sum(x => x.Amount)));
        foreach (var g in pending.Where(x => x.DueDate >= today).GroupBy(x => WeekStart(x.DueDate)).OrderBy(g => g.Key))
            model.ByWeek.Add(new($"أسبوع {g.Key:yyyy/MM/dd}", g.Count(), g.Where(x => x.Incoming).Sum(x => x.Amount), g.Where(x => !x.Incoming).Sum(x => x.Amount)));
        foreach (var g in pending.GroupBy(x => new DateOnly(x.DueDate.Year, x.DueDate.Month, 1)).OrderBy(g => g.Key))
            model.ByMonth.Add(new($"{g.Key:yyyy/MM}", g.Count(), g.Where(x => x.Incoming).Sum(x => x.Amount), g.Where(x => !x.Incoming).Sum(x => x.Amount)));
        var shown = all.Where(x => f.Status == null || x.Status == f.Status).OrderBy(x => x.Status == ChequeStatus.Pending ? 0 : 1).ThenBy(x => x.DueDate).ThenBy(x => x.Id).ToList();
        model.TotalRows = shown.Count;
        model.Rows = shown.Skip((model.Page - 1) * ChequePortfolioViewModel.PageSize).Take(ChequePortfolioViewModel.PageSize)
            .Select(x => new ChequeRow(x.Id, x.Number, x.Bank, x.PartyId, x.PartyName, x.Incoming, x.Amount, x.IssueDate, x.DueDate, x.Status, x.DueDate.DayNumber - today.DayNumber,
                x.Status == ChequeStatus.Pending && x.DueDate < today, x.PaymentId, x.Notes)).ToList();
        model.Accounts = (await treasury.ActiveAccounts()).Where(x => x.Type is CashAccountType.Bank or CashAccountType.Cash).ToList();
        model.Parties = await db.Parties.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        return model;
    }
}
