using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Dashboard;

namespace PlasticFactoryManagement.Services;

public class WorkbenchReadService(ApplicationDbContext db, DashboardService dashboard)
{
    public IQueryable<PartyBalanceViewModel> PartyBalances() => db.Parties.Select(p => new PartyBalanceViewModel
    {
        Id = p.Id, Name = p.Name, Kind = p.Kind,
        Balance = db.Set<LedgerEntry>().Where(e => e.PartyId == p.Id).Sum(e => e.Amount)
    });

    public async Task<DailyDashboardViewModel> Daily(DateOnly from, DateOnly to)
    {
        var today = BusinessClock.Today;
        return new DailyDashboardViewModel
        {
            From = from, To = to, Metrics = await dashboard.Dashboard(from, to),
            Recent = await RecentActivity(from, to),
            Stock = await db.Batches.Where(x => x.AvailableKg > 0).GroupBy(x => new { x.ItemId, x.Item.Name }).Select(g => new StockSummaryViewModel { ItemId = g.Key.ItemId, Name = g.Key.Name, Quantity = g.Sum(x => x.AvailableKg) }).OrderByDescending(x => x.Quantity).Take(5).ToListAsync(),
            Debts = await PartyBalances().Where(x => x.Balance > 0).OrderByDescending(x => x.Balance).Take(5).ToListAsync(),
            Cheques = await db.Set<Cheque>().Include(x => x.Party).Where(x => x.Status == ChequeStatus.Pending && x.DueDate <= today.AddDays(7)).OrderBy(x => x.DueDate).Take(8).ToListAsync(),
            Installments = await db.Set<AssociationInstallment>().Include(x => x.SavingAssociation).Include(x => x.Payments).Where(x => x.DueDate <= today.AddDays(7) && x.Payments.Where(p => p.Correction == null).Sum(p => p.Amount) < x.Amount).OrderBy(x => x.DueDate).Take(8).ToListAsync()
        };
    }

    private async Task<List<RecentActivityViewModel>> RecentActivity(DateOnly from, DateOnly to)
    {
        var documents = await db.Documents.AsNoTracking().Include(x => x.Party).Where(x => x.Date >= from && x.Date <= to).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
        var payments = await db.Set<PartyPayment>().AsNoTracking().Include(x => x.Party).Where(x => x.Date >= from && x.Date <= to).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
        var expenses = await db.Set<Expense>().AsNoTracking().Include(x => x.ExpenseCategory).Where(x => x.Date >= from && x.Date <= to).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
        var reversals = await db.Set<FinancialCorrection>().AsNoTracking().Where(x => x.Date >= from && x.Date <= to).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
        var activity = documents.Select(x => new RecentActivityViewModel { Title = Labels.Name(x.Kind), Detail = (x.Party?.Name ?? x.Number) + " · " + Labels.Name(x.Status), Url = DocumentLinks.Details(x), Date = x.Date, CreatedAt = x.CreatedAt, Amount = x.Total, Icon = x.Kind == DocumentKind.Purchase ? "↓" : x.Kind == DocumentKind.Sale ? "↑" : "↻" })
            .Concat(payments.Select(x => new RecentActivityViewModel { Title = x.Party.Kind == PartyKind.Customer ? "تحصيل من عميل" : "دفعة لمورد", Detail = x.Party.Name + (x.Cancelled ? " · ملغى" : ""), Url = DocumentLinks.Party(x.Party), Date = x.Date, CreatedAt = x.CreatedAt, Amount = x.Amount, Icon = "↔" }))
            .Concat(expenses.Select(x => new RecentActivityViewModel { Title = "مصروف", Detail = x.Description + (x.Correction != null ? " · معكوس" : ""), Url = "/FinancialCorrections/Reverse?kind=Expense&id=" + x.Id, Date = x.Date, CreatedAt = x.CreatedAt, Amount = x.Amount, Icon = "−" }));
        return activity.Concat(reversals.Select(x => new RecentActivityViewModel
        {
            Title = "عكس عملية مالية", Detail = x.Reason + " · " + x.CreatedBy, Date = x.Date, CreatedAt = x.CreatedAt,
            Amount = x.Amount, Icon = "↶", Url = "/FinancialCorrections/Reverse?kind="
                + (x.ExpenseId.HasValue ? "Expense&id=" + x.ExpenseId : x.WorkerAdvanceId.HasValue ? "WorkerAdvance&id=" + x.WorkerAdvanceId : "AssociationPayment&id=" + x.AssociationPaymentId)
        })).OrderByDescending(x => x.CreatedAt).Take(8).ToList();
    }

    public async Task<AccountsViewModel> Accounts(string tab, string? q, int page)
    {
        var today = BusinessClock.Today;
        var month = new DateOnly(today.Year, today.Month, 1);
        var balances = PartyBalances();
        var kind = tab == "suppliers" ? PartyKind.Supplier : PartyKind.Customer;
        return new AccountsViewModel
        {
            Tab = tab == "suppliers" ? tab : "customers", Query = q, Page = Math.Max(1, page),
            Receivables = await balances.Where(x => x.Kind == PartyKind.Customer && x.Balance > 0).SumAsync(x => x.Balance),
            Payables = await balances.Where(x => x.Kind == PartyKind.Supplier && x.Balance > 0).SumAsync(x => x.Balance),
            MonthExpenses = await db.Set<Expense>().Where(x => x.Date >= month && x.Date <= today).SumAsync(x => x.Amount)
                + await db.Set<FinancialCorrection>().Where(x => x.ExpenseId != null && x.Date >= month && x.Date <= today).SumAsync(x => x.Amount),
            Cheques = await db.Set<Cheque>().Include(x => x.Party).Where(x => x.Status == ChequeStatus.Pending && x.DueDate <= today.AddDays(7)).OrderBy(x => x.DueDate).ToListAsync(),
            Parties = await balances.Where(x => x.Kind == kind && (q == null || x.Name.Contains(q))).OrderByDescending(x => x.Balance).ThenBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync()
        };
    }

    public async Task<BatchWorkbenchViewModel> Batches(int? batchId, string? q, int page)
    {
        var batches = db.Batches.AsNoTracking().Include(x => x.Item).Include(x => x.DocumentLine).ThenInclude(x => x.Document).ThenInclude(x => x.Party);
        var model = new BatchWorkbenchViewModel
        {
            Query = q, Page = Math.Max(1, page),
            Batches = await batches.Where(x => x.AvailableKg > 0 && (q == null || x.Number.Contains(q) || x.Item.Name.Contains(q) || db.Set<BatchOrigin>().Any(o => o.BatchId == x.Id && o.SourceBatch.DocumentLine.Document.Party!.Name.Contains(q))))
                .OrderBy(x => x.Date).ThenBy(x => x.Id).Skip((Math.Max(1, page) - 1) * 30).Take(30).ToListAsync(),
            Selected = batchId.HasValue ? await batches.SingleOrDefaultAsync(x => x.Id == batchId) : null
        };
        if (model.Selected != null)
        {
            model.Origins = await db.Set<BatchOrigin>().Include(x => x.SourceBatch).ThenInclude(x => x.DocumentLine).ThenInclude(x => x.Document).ThenInclude(x => x.Party).Where(x => x.BatchId == batchId).ToListAsync();
            model.Children = await db.Set<BatchLineage>().Include(x => x.ChildBatch).ThenInclude(x => x.Item).Where(x => x.ParentBatchId == batchId).ToListAsync();
            // Stage names are configurable. This is a suggestion only; the form always permits another stage.
            if (model.Selected.Item.Stage == MaterialStage.SortedRaw)
                model.SuggestedStageId = await db.Set<ProductionStage>().Where(x => x.IsActive && x.Name.Contains("كسارة")).OrderBy(x => x.Id).Select(x => (int?)x.Id).FirstOrDefaultAsync();
            if (model.Selected.Item.Stage == MaterialStage.Crushed)
                model.SuggestedStageId = await db.Set<ProductionStage>().Where(x => x.IsActive && (x.Name.Contains("خرازة") || x.Name.Contains("تحبيب"))).OrderBy(x => x.Id).Select(x => (int?)x.Id).FirstOrDefaultAsync();
        }
        return model;
    }
}

