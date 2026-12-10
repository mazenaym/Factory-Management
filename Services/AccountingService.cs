using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// TASK-051: chart of accounts, settings, cutover, manual journal entries, general ledger and reconciliation.
// Automatic entries are posted only by JournalPostingService from the operational services.
public class AccountingService(ApplicationDbContext db, PostingService posting, JournalPostingService journal, FiscalService fiscal, PeriodGuard periods)
{
    public static readonly MappingField[] Fields =
    [
        new(nameof(AccountingSettings.CashParentAccountId), "الحساب الأب للخزائن (تجميعي)", [AccountType.Asset], true),
        new(nameof(AccountingSettings.BankParentAccountId), "الحساب الأب للبنوك (تجميعي)", [AccountType.Asset], true),
        new(nameof(AccountingSettings.MobileWalletsParentAccountId), "الحساب الأب للمحافظ الإلكترونية - فودافون كاش (تجميعي)", [AccountType.Asset], true),
        new(nameof(AccountingSettings.InstaPayParentAccountId), "الحساب الأب لحسابات إنستا باي (تجميعي)", [AccountType.Asset], true),
        new(nameof(AccountingSettings.BankFeesAccountId), "مصروفات رسوم الخدمات (بنك / محفظة / إنستا باي)", [AccountType.Expense]),
        new(nameof(AccountingSettings.ReceivablesAccountId), "مراقبة العملاء (ذمم مدينة)", [AccountType.Asset]),
        new(nameof(AccountingSettings.PayablesAccountId), "مراقبة الموردين (ذمم دائنة)", [AccountType.Liability]),
        new(nameof(AccountingSettings.InventoryAccountId), "المخزون", [AccountType.Asset]),
        new(nameof(AccountingSettings.CogsAccountId), "تكلفة البضاعة المباعة", [AccountType.Expense]),
        new(nameof(AccountingSettings.SalesRevenueAccountId), "إيرادات المبيعات", [AccountType.Revenue]),
        new(nameof(AccountingSettings.SalesReturnsAccountId), "مردودات المبيعات", [AccountType.Revenue]),
        new(nameof(AccountingSettings.SalesDiscountsAccountId), "خصم مسموح به", [AccountType.Revenue, AccountType.Expense]),
        new(nameof(AccountingSettings.PurchaseReturnsAccountId), "مردودات المشتريات", [AccountType.Expense, AccountType.Asset]),
        new(nameof(AccountingSettings.PurchaseDiscountsAccountId), "خصم مكتسب", [AccountType.Expense, AccountType.Revenue]),
        new(nameof(AccountingSettings.SalariesExpenseAccountId), "الأجور والمرتبات", [AccountType.Expense]),
        new(nameof(AccountingSettings.OvertimeExpenseAccountId), "أجور الوقت الإضافي", [AccountType.Expense]),
        new(nameof(AccountingSettings.SalariesPayableAccountId), "أجور مستحقة", [AccountType.Liability]),
        new(nameof(AccountingSettings.EmployeeAdvancesAccountId), "سلف العاملين", [AccountType.Asset]),
        new(nameof(AccountingSettings.DirectProductionClearingAccountId), "وسيط تكاليف التشغيل المباشرة", [AccountType.Liability, AccountType.Asset]),
        new(nameof(AccountingSettings.ProductionOverheadAccountId), "مصروفات تصنيع عامة غير موزعة", [AccountType.Expense]),
        new(nameof(AccountingSettings.PeriodOperatingExpenseAccountId), "مصروفات تشغيل عامة (افتراضي الفئات)", [AccountType.Expense]),
        new(nameof(AccountingSettings.InventoryLossAccountId), "خسائر فروق الجرد", [AccountType.Expense]),
        new(nameof(AccountingSettings.InventoryGainAccountId), "أرباح فروق الجرد", [AccountType.Revenue]),
        new(nameof(AccountingSettings.OpeningEquityAccountId), "أرصدة افتتاحية (حقوق ملكية)", [AccountType.Equity]),
        new(nameof(AccountingSettings.RetainedEarningsAccountId), "الأرباح المحتجزة", [AccountType.Equity]),
        new(nameof(AccountingSettings.ChequesInHandAccountId), "شيكات تحت التحصيل", [AccountType.Asset]),
    ];

    // Changing these after activation would move a reconciled balance to another account without an entry.
    private static readonly string[] LockedAfterActivation =
    [
        nameof(AccountingSettings.CashParentAccountId), nameof(AccountingSettings.BankParentAccountId), nameof(AccountingSettings.ReceivablesAccountId),
        nameof(AccountingSettings.MobileWalletsParentAccountId), nameof(AccountingSettings.InstaPayParentAccountId),
        nameof(AccountingSettings.PayablesAccountId), nameof(AccountingSettings.InventoryAccountId), nameof(AccountingSettings.EmployeeAdvancesAccountId),
        nameof(AccountingSettings.SalariesPayableAccountId), nameof(AccountingSettings.DirectProductionClearingAccountId)
    ];

    private static int Get(AccountingSettings s, string property) => (int)typeof(AccountingSettings).GetProperty(property)!.GetValue(s)!;

    // Control accounts are moved only by automatic entries; manual lines there would break reconciliation.
    private async Task<HashSet<int>> ControlAccounts(AccountingSettings s)
    {
        var set = new HashSet<int> { s.ReceivablesAccountId, s.PayablesAccountId, s.InventoryAccountId, s.EmployeeAdvancesAccountId, s.SalariesPayableAccountId };
        set.UnionWith(await db.Set<CashAccount>().Where(x => x.LinkedAccountId != null).Select(x => x.LinkedAccountId!.Value).ToListAsync());
        return set;
    }

    // ------------------------------------------------------------------ chart of accounts

    private async Task<Dictionary<int, decimal>> Balances(DateOnly? before = null) => await db.Set<JournalLine>()
        .Where(x => before == null || x.JournalEntry.Date < before)
        .GroupBy(x => x.AccountId).Select(g => new { g.Key, Balance = g.Sum(x => x.Debit - x.Credit) }).ToDictionaryAsync(x => x.Key, x => x.Balance);

    public async Task<ChartViewModel> Chart()
    {
        var accounts = await db.Set<Account>().AsNoTracking().OrderBy(x => x.Code).ToListAsync();
        var balances = await Balances();
        var children = accounts.ToLookup(x => x.ParentId);
        var result = new List<AccountNode>();
        decimal Visit(Account a, int depth)
        {
            var index = result.Count;
            result.Add(null!);
            var total = balances.GetValueOrDefault(a.Id) + children[a.Id].Sum(c => Visit(c, depth + 1));
            result[index] = new AccountNode(a.Id, a.Code, a.NameAr, a.Type, a.ParentId, a.IsPosting, a.IsActive, a.IsSystem, depth, total);
            return total;
        }
        foreach (var root in children[null]) Visit(root, 0);
        return new ChartViewModel { Accounts = result, ActivatedOn = (await journal.Settings()).ActivatedOn };
    }

    public async Task<AccountFormViewModel?> AccountForm(int id)
    {
        var a = await db.Set<Account>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        return a == null ? null : new AccountFormViewModel
        {
            Id = a.Id, Code = a.Code, NameAr = a.NameAr, Type = a.Type, ParentId = a.ParentId, IsPosting = a.IsPosting, IsSystem = a.IsSystem,
            Version = Convert.ToBase64String(a.Version), HasLines = await db.Set<JournalLine>().AnyAsync(x => x.AccountId == id)
        };
    }

    public Task<List<Account>> Headers() => db.Set<Account>().AsNoTracking().Where(x => !x.IsPosting).OrderBy(x => x.Code).ToListAsync();
    public Task<List<Account>> PostingAccounts(bool activeOnly = true) => db.Set<Account>().AsNoTracking().Where(x => x.IsPosting && (!activeOnly || x.IsActive)).OrderBy(x => x.Code).ToListAsync();

    public Task<int> SaveAccount(AccountFormViewModel f) => posting.Atomic(async () =>
    {
        var code = (f.Code ?? "").Trim();
        var name = (f.NameAr ?? "").Trim();
        Rules.Require(code.Length is > 0 and <= 20 && code.All(char.IsAsciiDigit), "كود الحساب أرقام فقط (حتى ٢٠ رقماً)");
        Rules.Require(name.Length is > 0 and <= 200, "اسم الحساب مطلوب (حتى ٢٠٠ حرف)");
        Rules.Require(Enum.IsDefined(f.Type), "نوع الحساب غير صحيح");
        Rules.Require(!await db.Set<Account>().AnyAsync(x => x.Code == code && x.Id != f.Id), "يوجد حساب بنفس الكود");
        Account? parent = null;
        if (f.ParentId is > 0)
        {
            parent = await db.Set<Account>().SingleOrDefaultAsync(x => x.Id == f.ParentId);
            Rules.Require(parent != null && !parent.IsPosting, "الحساب الأب يجب أن يكون حساباً تجميعياً");
            Rules.Require(parent!.Type == f.Type, "نوع الحساب يجب أن يطابق نوع الحساب الأب");
            Rules.Require(code.StartsWith(parent.Code) && code.Length > parent.Code.Length, $"كود الحساب يجب أن يبدأ بكود الأب {parent.Code}");
        }
        Account account;
        if (f.Id == 0)
        {
            account = new Account { IsSystem = false };
            db.Add(account);
        }
        else
        {
            account = await db.Set<Account>().SingleAsync(x => x.Id == f.Id);
            RowVersionGuard.Apply(db, account, f.Version);
            var hasLines = await db.Set<JournalLine>().AnyAsync(x => x.AccountId == account.Id);
            var hasChildren = await db.Set<Account>().AnyAsync(x => x.ParentId == account.Id);
            if (account.IsSystem)
                Rules.Require(account.Code == code && account.Type == f.Type && account.IsPosting == f.IsPosting && account.ParentId == parent?.Id,
                    "حساب نظام: يمكن تعديل الاسم فقط");
            Rules.Require(!hasLines || (account.Type == f.Type && account.Code == code && account.IsPosting == f.IsPosting), "لا يمكن تغيير كود أو نوع أو طبيعة حساب عليه قيود");
            Rules.Require(f.IsPosting || !hasLines, "الحساب عليه قيود؛ لا يمكن جعله تجميعياً");
            Rules.Require(!f.IsPosting || !hasChildren, "الحساب له حسابات فرعية؛ لا يمكن جعله حساب ترحيل");
            Rules.Require(!hasChildren || account.Type == f.Type, "لا يمكن تغيير نوع حساب له حسابات فرعية");
            for (var p = parent; p != null; p = p.ParentId == null ? null : await db.Set<Account>().SingleAsync(x => x.Id == p.ParentId))
                Rules.Require(p.Id != account.Id, "لا يمكن جعل الحساب أباً لنفسه");
        }
        account.Code = code;
        account.NameAr = name;
        account.Type = f.Type;
        account.ParentId = parent?.Id;
        account.IsPosting = f.IsPosting;
        await db.SaveChangesAsync();
        return account.Id;
    });

    public Task<int> SetAccountActive(int id, bool active) => posting.Atomic(async () =>
    {
        var account = await db.Set<Account>().SingleAsync(x => x.Id == id);
        if (!active)
        {
            var s = await journal.Settings();
            Rules.Require(Fields.All(f => Get(s, f.Property) != id) && !await db.Set<ExpenseCategoryAccount>().AnyAsync(x => x.AccountId == id),
                "الحساب مربوط في إعدادات المحاسبة أو بفئة مصروف؛ غيّر الربط أولاً");
            Rules.Require(!await db.Set<CashAccount>().AnyAsync(x => x.LinkedAccountId == id && x.IsActive), "الحساب مرتبط بخزنة أو بنك نشط؛ أوقف حساب الخزنة أولاً");
            Rules.Require(!await db.Set<Account>().AnyAsync(x => x.ParentId == id && x.IsActive), "أوقف الحسابات الفرعية أولاً");
            Rules.Require(await db.Set<JournalLine>().Where(x => x.AccountId == id).SumAsync(x => x.Debit - x.Credit) == 0, "رصيد الحساب لا يساوي صفراً؛ لا يمكن إيقافه");
        }
        else if (account.ParentId != null)
            Rules.Require(await db.Set<Account>().AnyAsync(x => x.Id == account.ParentId && x.IsActive), "فعّل الحساب الأب أولاً");
        account.IsActive = active;
        return id;
    });

    // ------------------------------------------------------------------ settings

    public async Task<AccountingSettingsViewModel> SettingsForm(AccountingSettingsViewModel? posted = null)
    {
        var s = await journal.Settings();
        var model = posted ?? new AccountingSettingsViewModel
        {
            Mappings = Fields.ToDictionary(f => f.Property, f => Get(s, f.Property)),
            CategoryAccounts = await db.Set<ExpenseCategoryAccount>().ToDictionaryAsync(x => x.ExpenseCategoryId, x => (int?)x.AccountId),
            Version = Convert.ToBase64String(s.Version)
        };
        model.Fields = Fields.ToList();
        model.Accounts = await db.Set<Account>().AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code).ToListAsync();
        model.Categories = await db.Set<ExpenseCategory>().AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        model.ActivatedOn = s.ActivatedOn;
        return model;
    }

    public Task<int> SaveSettings(AccountingSettingsViewModel f) => posting.Atomic(async () =>
    {
        var s = await db.Set<AccountingSettings>().SingleAsync();
        RowVersionGuard.Apply(db, s, f.Version);
        var accounts = await db.Set<Account>().ToDictionaryAsync(x => x.Id);
        foreach (var field in Fields)
        {
            Rules.Require(f.Mappings.TryGetValue(field.Property, out var id) && accounts.TryGetValue(id, out var a), "اختر حساباً لكل بند: " + field.Label);
            var account = accounts[id];
            Rules.Require(account.IsActive && account.IsPosting != field.Header && field.Types.Contains(account.Type),
                $"الحساب المختار لبند «{field.Label}» غير مناسب: يجب أن يكون {(field.Header ? "تجميعياً" : "حساب ترحيل")} نشطاً من نوع {string.Join(" / ", field.Types.Select(Labels.Accounting))}");
            Rules.Require(s.ActivatedOn == null || !LockedAfterActivation.Contains(field.Property) || Get(s, field.Property) == id,
                $"لا يمكن تغيير حساب «{field.Label}» بعد تفعيل المحاسبة لأنه يطابق رصيداً تشغيلياً");
            typeof(AccountingSettings).GetProperty(field.Property)!.SetValue(s, id);
            account.IsSystem = true;
        }
        var categories = await db.Set<ExpenseCategory>().ToListAsync();
        var links = await db.Set<ExpenseCategoryAccount>().ToDictionaryAsync(x => x.ExpenseCategoryId);
        foreach (var c in categories)
        {
            var id = f.CategoryAccounts.GetValueOrDefault(c.Id);
            var link = links.GetValueOrDefault(c.Id);
            if (id is > 0)
            {
                Rules.Require(accounts.TryGetValue(id.Value, out var a) && a.IsActive && a.IsPosting && a.Type == AccountType.Expense, "حساب فئة المصروف يجب أن يكون حساب مصروف نشطاً: " + c.Name);
                if (link == null) db.Add(new ExpenseCategoryAccount { ExpenseCategoryId = c.Id, AccountId = id.Value });
                else link.AccountId = id.Value;
            }
            else if (link != null) db.Remove(link); // a mapping row is configuration, not a posted record
        }
        return s.Id;
    });

    // ------------------------------------------------------------------ cutover

    // Latest business date already in the operational ledgers; the cutover cannot precede it.
    private async Task<DateOnly?> LatestOperationalDate()
    {
        var dates = new[]
        {
            await db.Documents.MaxAsync(x => (DateOnly?)x.Date),
            await db.Set<CashTransaction>().MaxAsync(x => (DateOnly?)x.Date),
            await db.Set<LedgerEntry>().MaxAsync(x => (DateOnly?)x.Date),
            await db.Set<WorkerAdvance>().MaxAsync(x => (DateOnly?)x.Date),
            await db.Set<Expense>().MaxAsync(x => (DateOnly?)x.Date),
            await db.Set<Payroll>().MaxAsync(x => x.PaidDate),
        };
        return dates.Max();
    }

    private async Task<JournalPostingService.Lines> OpeningLines(AccountingSettings s)
    {
        var lines = new JournalPostingService.Lines();
        foreach (var cash in await db.Set<CashAccount>().Where(x => x.CurrentBalance != 0).OrderBy(x => x.Id).ToListAsync())
            lines.Add(await journal.CashGl(cash), cash.CurrentBalance, null, cash.Name);
        lines.Add(s.InventoryAccountId, await db.Batches.SumAsync(x => x.RemainingCost), null, "مخزون = مجموع تكلفة الدفعات المتبقية");
        var parties = await db.Set<LedgerEntry>().GroupBy(x => new { x.PartyId, x.Party.Kind }).Select(g => new { g.Key.PartyId, g.Key.Kind, Balance = g.Sum(x => x.Amount) })
            .Where(x => x.Balance != 0).OrderBy(x => x.PartyId).ToListAsync();
        foreach (var p in parties)
            if (p.Kind == PartyKind.Customer) lines.Add(s.ReceivablesAccountId, p.Balance, p.PartyId, "رصيد عميل");
            else lines.Add(s.PayablesAccountId, -p.Balance, p.PartyId, "رصيد مورد");
        lines.Add(s.EmployeeAdvancesAccountId, await OutstandingAdvances(), null, "سلف عاملين قائمة");
        lines.Add(s.SalariesPayableAccountId, -await UnpaidPayroll(), null, "أجور معتمدة غير مصروفة");
        lines.Add(s.OpeningEquityAccountId, lines.Sum(x => x.Credit) - lines.Sum(x => x.Debit), null, "رصيد موازن");
        return lines;
    }

    private Task<decimal> OutstandingAdvances() => db.Set<WorkerAdvance>().Where(x => x.Correction == null).SumAsync(x => x.Amount - x.DeductedAmount);
    private Task<decimal> UnpaidPayroll() => db.Set<PayrollLine>().Where(x => x.Payroll.Status == PayrollStatus.Finalized).SumAsync(x => x.Net);

    private async Task<bool> HasEntriesBeyondOpening() => await db.Set<JournalEntry>()
        .AnyAsync(x => x.SourceType != JournalSourceType.Opening && !(x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == JournalSourceType.Opening));

    public async Task<ActivationViewModel> ActivationPreview(DateOnly? date = null)
    {
        var s = await journal.Settings();
        var model = new ActivationViewModel { Date = date ?? BusinessClock.Today, ActivatedOn = s.ActivatedOn, EarliestDate = await LatestOperationalDate(), OpeningEntryId = s.OpeningEntryId };
        if (s.ActivatedOn != null)
        {
            model.CanDeactivate = !await HasEntriesBeyondOpening();
            return model;
        }
        // Preview only: reads balances and builds lines without saving (cash GL accounts are created on activation).
        var accounts = await db.Set<Account>().AsNoTracking().ToDictionaryAsync(x => x.Id);
        var names = await db.Parties.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name);
        var lines = new List<PreviewLine>();
        foreach (var cash in await db.Set<CashAccount>().AsNoTracking().Where(x => x.CurrentBalance != 0).OrderBy(x => x.Id).ToListAsync())
        {
            var gl = cash.LinkedAccountId is { } id ? accounts[id] : null;
            lines.Add(new(gl?.Code ?? "جديد", gl?.NameAr ?? cash.Name, "", Math.Max(cash.CurrentBalance, 0), Math.Max(-cash.CurrentBalance, 0)));
        }
        var rest = new JournalPostingService.Lines();
        rest.Add(s.InventoryAccountId, await db.Batches.SumAsync(x => x.RemainingCost));
        var parties = await db.Set<LedgerEntry>().GroupBy(x => new { x.PartyId, x.Party.Kind }).Select(g => new { g.Key.PartyId, g.Key.Kind, Balance = g.Sum(x => x.Amount) })
            .Where(x => x.Balance != 0).OrderBy(x => x.PartyId).ToListAsync();
        foreach (var p in parties)
            rest.Add(p.Kind == PartyKind.Customer ? s.ReceivablesAccountId : s.PayablesAccountId, p.Kind == PartyKind.Customer ? p.Balance : -p.Balance, p.PartyId);
        rest.Add(s.EmployeeAdvancesAccountId, await OutstandingAdvances());
        rest.Add(s.SalariesPayableAccountId, -await UnpaidPayroll());
        lines.AddRange(rest.Select(l => new PreviewLine(accounts[l.AccountId].Code, accounts[l.AccountId].NameAr, l.PartyId is { } pid ? names[pid] : "", l.Debit, l.Credit)));
        var balance = lines.Sum(x => x.Credit) - lines.Sum(x => x.Debit);
        var equity = accounts[s.OpeningEquityAccountId];
        if (balance != 0) lines.Add(new(equity.Code, equity.NameAr, "", Math.Max(balance, 0), Math.Max(-balance, 0)));
        model.Lines = lines;
        return model;
    }

    public Task<int> Activate(ActivationViewModel f) => posting.Idempotent(f.RequestKey, "AccountingActivation", new { f.Date }, async () =>
    {
        var s = await db.Set<AccountingSettings>().SingleAsync();
        Rules.Require(s.ActivatedOn == null, "المحاسبة مفعلة بالفعل");
        Rules.Require(f.Date != default && f.Date <= BusinessClock.Today, "تاريخ التفعيل لا يكون في المستقبل");
        var latest = await LatestOperationalDate();
        Rules.Require(latest == null || f.Date >= latest, $"تاريخ التفعيل يجب ألا يسبق آخر عملية مسجلة ({latest:yyyy/MM/dd})؛ لا يتم ترحيل أي عملية بأثر رجعي");
        foreach (var cash in await db.Set<CashAccount>().Where(x => x.LinkedAccountId == null).ToListAsync())
            await journal.CashGl(cash);
        // TASK-052: seed the fiscal year of the cutover date (and any later calendar year up to today).
        await fiscal.EnsureYears(f.Date, BusinessClock.Today);
        var lines = await OpeningLines(s);
        var entry = await journal.Post(JournalSourceType.Opening, null, f.Date, "قيد افتتاحي — تفعيل المحاسبة", lines, requestKey: f.RequestKey);
        s.ActivatedOn = f.Date;
        await db.SaveChangesAsync();
        s.OpeningEntryId = entry?.Id;
        return entry?.Id ?? 0;
    });

    // One-way unless nothing beyond the opening entry was posted; the opening entry is reversed, never deleted.
    public Task<int> Deactivate() => posting.Atomic(async () =>
    {
        var s = await db.Set<AccountingSettings>().SingleAsync();
        Rules.Require(s.ActivatedOn != null, "المحاسبة غير مفعلة");
        Rules.Require(!await HasEntriesBeyondOpening(), "تم ترحيل قيود بعد القيد الافتتاحي؛ لا يمكن إلغاء التفعيل");
        if (s.OpeningEntryId is { } openingId)
        {
            var opening = await db.Set<JournalEntry>().Include(x => x.Lines).SingleAsync(x => x.Id == openingId);
            opening.Status = JournalStatus.Reversed;
            await journal.Post(JournalSourceType.Reversal, null, opening.Date, "إلغاء تفعيل المحاسبة: عكس " + opening.Number,
                opening.Lines.Select(l => new JournalPostingService.Line(l.AccountId, l.Credit, l.Debit, l.PartyId, l.Description)).ToList(), opening, JournalSourceType.Opening, reversalReason: "إلغاء التفعيل");
        }
        s.ActivatedOn = null;
        s.OpeningEntryId = null;
        return s.Id;
    });

    // ------------------------------------------------------------------ journal

    public async Task<JournalListViewModel> Journal(JournalFilter f)
    {
        f.Page = Math.Max(1, f.Page);
        var q = db.Set<JournalEntry>().AsNoTracking().AsQueryable();
        if (f.From != null) q = q.Where(x => x.Date >= f.From);
        if (f.To != null) q = q.Where(x => x.Date <= f.To);
        if (f.Source != null) q = q.Where(x => x.SourceType == f.Source || x.OriginalSourceType == f.Source);
        if (f.AccountId != null) q = q.Where(x => x.Lines.Any(l => l.AccountId == f.AccountId));
        if (f.PartyId != null) q = q.Where(x => x.Lines.Any(l => l.PartyId == f.PartyId));
        if (!string.IsNullOrWhiteSpace(f.Number)) q = q.Where(x => x.Number.Contains(f.Number.Trim()));
        return new JournalListViewModel
        {
            Filter = f,
            Rows = await q.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).Skip((f.Page - 1) * 50).Take(50)
                .Select(x => new JournalRow(x.Id, x.Number, x.Date, x.Description, x.SourceType, x.OriginalSourceType, x.Status, x.Lines.Sum(l => l.Debit))).ToListAsync(),
            Accounts = await PostingAccounts(false),
            Parties = await db.Parties.AsNoTracking().OrderBy(x => x.Name).ToListAsync()
        };
    }

    public async Task<JournalEntryViewModel?> Entry(int id)
    {
        var e = await db.Set<JournalEntry>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (e == null) return null;
        var (url, label) = await Source(e.SourceType == JournalSourceType.Reversal ? e.OriginalSourceType!.Value : e.SourceType, e.SourceId);
        return new JournalEntryViewModel
        {
            Entry = e, SourceUrl = url, SourceLabel = label,
            Lines = await db.Set<JournalLine>().AsNoTracking().Where(x => x.JournalEntryId == id).OrderBy(x => x.Id)
                .Select(x => new EntryLineRow(x.Account.Code, x.Account.NameAr, x.Party != null ? x.Party.Name : null, x.PartyId, x.Debit, x.Credit, x.Description, x.AccountId)).ToListAsync(),
            ReversedBy = await db.Set<JournalEntry>().AsNoTracking().SingleOrDefaultAsync(x => x.ReversalOfEntryId == id),
            ReversalOfNumber = e.ReversalOfEntryId == null ? null : await db.Set<JournalEntry>().Where(x => x.Id == e.ReversalOfEntryId).Select(x => x.Number).SingleAsync()
        };
    }

    // Link from an entry to the operational record that produced it (Finance screens only).
    public static string? SourceUrl(JournalSourceType type, int? id) => id == null ? null : type switch
    {
        JournalSourceType.Sale => $"/Sales/Details/{id}",
        JournalSourceType.Purchase => $"/Purchases/Details/{id}",
        JournalSourceType.Sorting => $"/Sorting/Details/{id}",
        JournalSourceType.Production => $"/Production/Details/{id}",
        JournalSourceType.OpeningInventory => $"/Inventory/OpeningDetails/{id}",
        JournalSourceType.InventoryAdjustment => $"/InventoryAdjustments/Document/{id}",
        JournalSourceType.SalesReturn => $"/SalesReturns/Details/{id}",
        JournalSourceType.PurchaseReturn => $"/PurchaseReturns/Details/{id}",
        JournalSourceType.Cheque => $"/Cheques?focusId={id}#cheque-{id}",
        JournalSourceType.Expense => $"/Expenses/Details/{id}",
        JournalSourceType.PayrollAccrual or JournalSourceType.PayrollPayment => $"/Payroll/Details/{id}",
        JournalSourceType.Advance => "/WorkerAdvances",
        JournalSourceType.Transfer => $"/Treasury/Transfers?focusId={id}#transfer-{id}",
        _ => null
    };

    private async Task<(string? Url, string Label)> Source(JournalSourceType type, int? id)
    {
        var label = Labels.Journal(type);
        if (type == JournalSourceType.Opening) return ("/Accounting/Activation", label);
        if (type == JournalSourceType.YearClosing) return ("/Fiscal", label);
        if (id == null) return (null, label);
        switch (type)
        {
            case JournalSourceType.Payment:
                var p = await db.Set<PartyPayment>().Where(x => x.Id == id).Select(x => new { x.PartyId, x.Party.Kind }).SingleOrDefaultAsync();
                return (p == null ? null : $"/{(p.Kind == PartyKind.Customer ? "Customers" : "Suppliers")}/Details/{p.PartyId}", label);
            case JournalSourceType.PartyOpening:
                var kind = await db.Parties.Where(x => x.Id == id).Select(x => (PartyKind?)x.Kind).SingleOrDefaultAsync();
                return (kind == null ? null : $"/{(kind == PartyKind.Customer ? "Customers" : "Suppliers")}/Details/{id}", label);
            case JournalSourceType.CashOpening:
                var account = await db.Set<CashTransaction>().Where(x => x.Id == id).Select(x => (int?)x.CashAccountId).SingleOrDefaultAsync();
                return (account == null ? null : $"/Treasury/Statement/{account}", label);
            default:
                return (SourceUrl(type, id), label);
        }
    }

    public async Task<ManualEntryViewModel> ManualForm(ManualEntryViewModel? posted = null)
    {
        var model = posted ?? new ManualEntryViewModel();
        var s = await journal.Settings();
        var control = await ControlAccounts(s);
        model.Accounts = (await PostingAccounts()).Where(x => !control.Contains(x.Id)).ToList();
        model.Parties = await db.Parties.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        while (model.Lines.Count < 2) model.Lines.Add(new());
        return model;
    }

    public Task<int> Manual(ManualEntryViewModel f) => posting.Idempotent(f.RequestKey, "ManualJournal",
        new { f.Date, f.Description, Lines = f.Lines.Select(x => new { x.AccountId, Debit = x.Debit.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), Credit = x.Credit.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), x.PartyId, x.Description }) }, async () =>
    {
        var s = await journal.Settings();
        Rules.Require(s.ActivatedOn != null, "فعّل المحاسبة أولاً من شاشة تفعيل المحاسبة");
        Rules.Require(f.Date != default && f.Date <= BusinessClock.Today, "تاريخ القيد غير صحيح");
        Rules.Require(f.Date >= s.ActivatedOn, $"تاريخ القيد يجب أن يكون من تاريخ تفعيل المحاسبة ({s.ActivatedOn:yyyy/MM/dd})");
        Rules.Require(!string.IsNullOrWhiteSpace(f.Description) && f.Description.Trim().Length <= 500, "البيان مطلوب (حتى ٥٠٠ حرف)");
        var lines = f.Lines.Where(x => x.AccountId > 0 || x.Debit != 0 || x.Credit != 0).ToList();
        Rules.Require(lines.Count is >= 2 and <= 100, "القيد يحتاج سطرين على الأقل (حتى ١٠٠ سطر)");
        var control = await ControlAccounts(s);
        foreach (var l in lines)
        {
            Rules.Require(l.AccountId > 0, "اختر الحساب لكل سطر");
            Rules.Require(!control.Contains(l.AccountId), "لا يمكن القيد يدوياً على حسابات المراقبة (العملاء، الموردين، المخزون، الخزائن والبنوك، سلف وأجور العاملين)؛ استخدم الشاشة التشغيلية");
            Rules.Require((l.Debit > 0) != (l.Credit > 0) && l.Debit >= 0 && l.Credit >= 0, "كل سطر مدين أو دائن فقط بقيمة موجبة");
            Rules.Require(Rules.Money(l.Debit) == l.Debit && Rules.Money(l.Credit) == l.Credit && l.Debit + l.Credit <= 999999999, "المبالغ بمنزلتين عشريتين");
            Rules.Require((l.Description ?? "").Length <= 500, "بيان السطر حتى ٥٠٠ حرف");
            if (l.PartyId is > 0) Rules.Require(await db.Parties.AnyAsync(x => x.Id == l.PartyId), "الطرف غير موجود");
        }
        Rules.Require(lines.Sum(x => x.Debit) == lines.Sum(x => x.Credit), $"القيد غير متوازن: المدين {lines.Sum(x => x.Debit):0.00} والدائن {lines.Sum(x => x.Credit):0.00}");
        var entry = await journal.Post(JournalSourceType.Manual, null, f.Date, f.Description,
            lines.Select(x => new JournalPostingService.Line(x.AccountId, x.Debit, x.Credit, x.PartyId is > 0 ? x.PartyId : null, x.Description ?? "")).ToList(), requestKey: f.RequestKey);
        await db.SaveChangesAsync();
        return entry!.Id;
    });

    // Only manual entries are reversed here; automatic entries follow their source's cancellation.
    public Task<int> ReverseManual(ReverseEntryViewModel f) => posting.Idempotent(f.RequestKey, "ManualJournalReversal", new { f.Id, f.Date, f.Reason }, async () =>
    {
        var e = await db.Set<JournalEntry>().Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == f.Id);
        Rules.Require(e != null, "القيد غير موجود");
        Rules.Require(e!.SourceType == JournalSourceType.Manual, "القيود الآلية تُعكس بإلغاء العملية الأصلية من شاشتها");
        Rules.Require(e.Status == JournalStatus.Posted, "تم عكس القيد بالفعل");
        Rules.Require(!string.IsNullOrWhiteSpace(f.Reason) && f.Reason.Length <= 1000, "سبب العكس مطلوب (حتى ١٠٠٠ حرف)");
        Rules.Require(f.Date >= e.Date && f.Date <= BusinessClock.Today, "تاريخ العكس من تاريخ القيد وحتى اليوم");
        await periods.RequireOriginal(e.Date, "القيد " + e.Number);
        e.Status = JournalStatus.Reversed;
        var reversal = await journal.Post(JournalSourceType.Reversal, null, f.Date, "عكس " + e.Number + ": " + f.Reason.Trim(),
            e.Lines.Select(l => new JournalPostingService.Line(l.AccountId, l.Credit, l.Debit, l.PartyId, l.Description)).ToList(), e, JournalSourceType.Manual, f.RequestKey, f.Reason);
        await db.SaveChangesAsync();
        return reversal!.Id;
    });

    // ------------------------------------------------------------------ general ledger

    public async Task<GeneralLedgerViewModel> Ledger(int? accountId, DateOnly? from, DateOnly? to)
    {
        var end = to ?? BusinessClock.Today;
        var start = from ?? new DateOnly(end.Year, 1, 1);
        if (start > end) (start, end) = (end, start);
        var model = new GeneralLedgerViewModel { From = start, To = end, Accounts = await PostingAccounts(false) };
        if (accountId == null) return model;
        model.Account = await db.Set<Account>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == accountId && x.IsPosting);
        if (model.Account == null) return model;
        var lines = db.Set<JournalLine>().Where(x => x.AccountId == accountId);
        model.OpeningBalance = await lines.Where(x => x.JournalEntry.Date < start).SumAsync(x => x.Debit - x.Credit);
        var rows = await lines.Where(x => x.JournalEntry.Date >= start && x.JournalEntry.Date <= end).OrderBy(x => x.JournalEntry.Date).ThenBy(x => x.JournalEntryId).ThenBy(x => x.Id)
            .Select(x => new { x.JournalEntryId, x.JournalEntry.Number, x.JournalEntry.Date, Description = x.Description == "" ? x.JournalEntry.Description : x.Description,
                Party = x.Party != null ? x.Party.Name : null, x.Debit, x.Credit, x.JournalEntry.SourceType, x.JournalEntry.OriginalSourceType, x.JournalEntry.SourceId }).ToListAsync();
        var running = model.OpeningBalance;
        foreach (var r in rows)
        {
            running += r.Debit - r.Credit;
            var type = r.SourceType == JournalSourceType.Reversal ? r.OriginalSourceType!.Value : r.SourceType;
            model.Rows.Add(new LedgerRow(r.JournalEntryId, r.Number, r.Date, r.Description, r.Party, r.Debit, r.Credit, running, SourceUrl(type, r.SourceId), Labels.Journal(r.SourceType)));
        }
        model.ClosingBalance = running;
        return model;
    }

    // ------------------------------------------------------------------ reconciliation

    // Differences are reported, never fixed silently.
    public async Task<IntegrityViewModel> Integrity()
    {
        var s = await journal.Settings();
        var model = new IntegrityViewModel { ActivatedOn = s.ActivatedOn };
        var balances = await Balances();
        decimal Gl(int id) => balances.GetValueOrDefault(id);
        var debit = await db.Set<JournalLine>().SumAsync(x => x.Debit);
        var credit = await db.Set<JournalLine>().SumAsync(x => x.Credit);
        model.Checks.Add(new("إجمالي المدين = إجمالي الدائن", debit, credit, "/Accounting/Journal"));
        model.UnbalancedEntries = await db.Set<JournalEntry>().Where(e => e.Lines.Sum(l => l.Debit) != e.Lines.Sum(l => l.Credit) || !e.Lines.Any()).Select(e => e.Number).ToListAsync();
        if (s.ActivatedOn == null) return model;
        var parties = await db.Set<LedgerEntry>().GroupBy(x => x.Party.Kind).Select(g => new { g.Key, Balance = g.Sum(x => x.Amount) }).ToListAsync();
        model.Checks.Add(new("العملاء: حساب المراقبة = أرصدة كشوف العملاء", Gl(s.ReceivablesAccountId), parties.Where(x => x.Key == PartyKind.Customer).Sum(x => x.Balance), $"/Accounting/Ledger?accountId={s.ReceivablesAccountId}"));
        model.Checks.Add(new("الموردون: حساب المراقبة = أرصدة كشوف الموردين", -Gl(s.PayablesAccountId), parties.Where(x => x.Key == PartyKind.Supplier).Sum(x => x.Balance), $"/Accounting/Ledger?accountId={s.PayablesAccountId}"));
        model.Checks.Add(new("المخزون = مجموع التكلفة المتبقية للدفعات", Gl(s.InventoryAccountId), await db.Batches.SumAsync(x => x.RemainingCost), $"/Accounting/Ledger?accountId={s.InventoryAccountId}"));
        model.Checks.Add(new("سلف العاملين = السلف القائمة", Gl(s.EmployeeAdvancesAccountId), await OutstandingAdvances(), $"/Accounting/Ledger?accountId={s.EmployeeAdvancesAccountId}"));
        model.Checks.Add(new("أجور مستحقة = كشوف معتمدة غير مصروفة", -Gl(s.SalariesPayableAccountId), await UnpaidPayroll(), $"/Accounting/Ledger?accountId={s.SalariesPayableAccountId}"));
        foreach (var cash in await db.Set<CashAccount>().AsNoTracking().OrderBy(x => x.Type).ThenBy(x => x.Name).ToListAsync())
            model.Checks.Add(new("الخزنة/البنك: " + cash.Name, cash.LinkedAccountId is { } id ? Gl(id) : 0, cash.CurrentBalance,
                cash.LinkedAccountId is { } link ? $"/Accounting/Ledger?accountId={link}" : null));
        return model;
    }
}
