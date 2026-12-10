using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// Treasury: cash and bank accounts. Every money event posts exactly one CashTransaction and keeps
// CashAccount.CurrentBalance equal to SUM(CashTransaction.Amount). Callers are always inside PostingService.
public class TreasuryService(ApplicationDbContext db, PostingService posting, JournalPostingService journal, PeriodGuard periods)
{
    public const string CashDefaultName = "الخزنة الرئيسية";
    public const string BankDefaultName = "البنك الرئيسي";

    // Long-lived contexts may hold an account loaded before another request posted to it. Inside the posting lock the
    // row is re-read unless this request already changed it (several movements on one account in one posting).
    private async Task<CashAccount?> Fresh(System.Linq.Expressions.Expression<Func<CashAccount, bool>> filter)
    {
        var account = await db.Set<CashAccount>().SingleOrDefaultAsync(filter);
        if (account != null && db.Entry(account).State == EntityState.Unchanged)
            await db.Entry(account).ReloadAsync();
        return account;
    }

    // ---- TASK-059 method -> account mapping: the single place the rule lives (documented in docs/TASK-059.md) ----
    //   Cash -> Cash accounts | BankTransfer -> Bank accounts | VodafoneCash -> VodafoneCash accounts | InstaPay -> InstaPay accounts
    //   Other -> any active account | Cheque -> never directly: only the cheque module posts it, when cashing, to a Cash or Bank account.
    public static IReadOnlyList<CashAccountType>? AccountTypesFor(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => [CashAccountType.Cash],
        PaymentMethod.BankTransfer => [CashAccountType.Bank],
        PaymentMethod.VodafoneCash => [CashAccountType.VodafoneCash],
        PaymentMethod.InstaPay => [CashAccountType.InstaPay],
        PaymentMethod.Cheque => [CashAccountType.Bank, CashAccountType.Cash],
        _ => null
    };

    // The single account type of a method (null for Other and for Cheque, which may land in two types).
    public static CashAccountType? TypeFor(PaymentMethod method) => AccountTypesFor(method) is { Count: 1 } one ? one[0] : null;

    public static PaymentMethod MethodFor(CashAccountType type) => type switch
    {
        CashAccountType.Cash => PaymentMethod.Cash,
        CashAccountType.Bank => PaymentMethod.BankTransfer,
        CashAccountType.VodafoneCash => PaymentMethod.VodafoneCash,
        _ => PaymentMethod.InstaPay
    };

    private static string MismatchMessage(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "الدفع النقدي يكون من حساب خزنة",
        PaymentMethod.BankTransfer => "التحويل البنكي يكون من حساب بنكي",
        PaymentMethod.VodafoneCash => "فودافون كاش يكون من حساب محفظة فودافون كاش",
        PaymentMethod.InstaPay => "إنستا باي يكون من حساب إنستا باي",
        _ => "صرف الشيك يكون في خزنة نقدية أو حساب بنكي"
    };

    private Task<CashAccount?> DefaultOf(CashAccountType type) => type switch
    {
        CashAccountType.Cash => Fresh(x => x.IsDefaultForCash),
        CashAccountType.Bank => Fresh(x => x.IsDefaultForBank),
        CashAccountType.VodafoneCash => Fresh(x => x.IsDefaultForVodafoneCash),
        _ => Fresh(x => x.IsDefaultForInstaPay)
    };

    // Chosen account must be active and match the method (see AccountTypesFor). Without a choice the default account of the
    // method's type is used (cheques default to the bank, "other" to the main cash account).
    internal async Task<CashAccount> Resolve(int? accountId, PaymentMethod method)
    {
        var types = AccountTypesFor(method);
        CashAccount? account;
        if (accountId is > 0)
        {
            account = await Fresh(x => x.Id == accountId);
            Rules.Require(account != null && account.IsActive, "اختر حساب خزنة أو بنك أو محفظة نشطاً");
            Rules.Require(types == null || types.Contains(account!.Type), MismatchMessage(method));
            return account!;
        }
        var defaultType = types?[0] ?? CashAccountType.Cash;
        account = await DefaultOf(defaultType);
        Rules.Require(account != null && account.IsActive, $"لا يوجد حساب افتراضي نشط من نوع {Labels.Treasury(defaultType)} لطريقة الدفع. اختر الحساب أو أنشئ حساباً وحدّده افتراضياً من شاشة الخزنة والبنوك.");
        return account!;
    }

    internal async Task<CashAccount> ResolveAny(int? accountId) => accountId is > 0
        ? await Resolve(accountId, PaymentMethod.Other)
        : await Resolve(null, PaymentMethod.Cash);

    // The only place that changes CurrentBalance. Overdraft is rejected unless the account allows it.
    internal CashTransaction Post(CashAccount account, CashTransaction movement)
    {
        Rules.Require(movement.Amount != 0, "قيمة الحركة يجب ألا تكون صفراً");
        Rules.Amount(Math.Abs(movement.Amount));
        Rules.Require(account.IsActive, "الحساب " + account.Name + " غير نشط. فعّله أولاً.");
        Rules.Require(movement.Amount > 0 || account.AllowNegative || account.CurrentBalance + movement.Amount >= 0,
            $"الرصيد غير كافٍ في {account.Name}: المتاح {account.CurrentBalance:0.00} ج.م والمطلوب {-movement.Amount:0.00} ج.م");
        movement.CashAccount = account;
        if (movement.Description.Length > 500) movement.Description = movement.Description[..500];
        account.CurrentBalance += movement.Amount;
        db.Entry(account).Property(x => x.UpdatedAt).IsModified = true;
        db.Add(movement);
        return movement;
    }

    // Original retained; reversal is a new movement on the same account with the same source links. A fee charged for the
    // movement (TASK-059) is reversed with it, so cancelling the parent always gives the fee back.
    internal async Task<CashTransaction> Reverse(CashTransaction original, DateOnly date, string reason)
    {
        Rules.Require(original.Kind != CashTransactionKind.Fee, "رسوم الخدمة تُعكس مع الحركة الأصلية");
        var reversal = await ReverseOne(original, date, reason);
        var fees = await db.Set<CashTransaction>().Where(x => x.ParentTransactionId == original.Id && x.Kind == CashTransactionKind.Fee
            && !db.Set<CashTransaction>().Any(r => r.ReversalOfTransactionId == x.Id)).OrderBy(x => x.Id).ToListAsync();
        foreach (var fee in fees)
        {
            await ReverseOne(fee, date, reason);
            await journal.ReverseFee(fee, date, reason);
        }
        return reversal;
    }

    private async Task<CashTransaction> ReverseOne(CashTransaction original, DateOnly date, string reason)
    {
        Rules.Require(original.Kind != CashTransactionKind.Reversal, "لا يمكن عكس حركة عكسية");
        Rules.Require(!await db.Set<CashTransaction>().AnyAsync(x => x.ReversalOfTransactionId == original.Id), "تم عكس هذه الحركة بالفعل");
        var account = (await Fresh(x => x.Id == original.CashAccountId))!;
        return Post(account, new CashTransaction
        {
            Date = date, Amount = -original.Amount, Kind = CashTransactionKind.Reversal, ReversalOf = original,
            Description = "عكس: " + reason.Trim(), PaymentId = original.PaymentId, ExpenseId = original.ExpenseId, PayrollId = original.PayrollId,
            WorkerAdvanceId = original.WorkerAdvanceId, TransferId = original.TransferId, ChequeId = original.ChequeId
        });
    }

    // Reverses the live (not yet reversed) movement of a source, if one exists. Fee rows follow their parent.
    internal async Task ReverseSource(IQueryable<CashTransaction> source, DateOnly date, string reason)
    {
        var originals = await source.Where(x => x.Kind != CashTransactionKind.Reversal && x.Kind != CashTransactionKind.Fee
            && !db.Set<CashTransaction>().Any(r => r.ReversalOfTransactionId == x.Id)).OrderBy(x => x.Id).ToListAsync();
        foreach (var original in originals)
            await Reverse(original, date, reason);
    }

    // ---- TASK-059 service fee ----
    // Fee of an account for one movement: Percent% of the amount plus the fixed fee, 2 decimals.
    public static decimal FeeFor(CashAccount account, decimal amount) => Rules.Money(Math.Abs(amount) * (account.FeePercent ?? 0) / 100 + (account.FixedFee ?? 0));

    // Posts the optional service fee as its own movement (Kind = Fee) linked to the parent, on the same account, with the same
    // source links so statements and cancellations treat it as part of the parent. Posted to the GL bank-fees expense account.
    internal async Task<CashTransaction?> ApplyFee(CashAccount account, CashTransaction parent, bool apply)
    {
        if (!apply) return null;
        Rules.Require(account.SupportsFee && (account.FeePercent > 0 || account.FixedFee > 0), $"لا توجد رسوم خدمة محددة للحساب {account.Name}. حدّد النسبة أو الرسم الثابت من شاشة الحساب.");
        Rules.Require(parent.Kind is not (CashTransactionKind.Opening or CashTransactionKind.Fee or CashTransactionKind.Reversal), "لا تُطبق رسوم على هذه الحركة");
        var fee = FeeFor(account, parent.Amount);
        if (fee == 0) return null;
        var movement = Post(account, new CashTransaction
        {
            Date = parent.Date, Amount = -fee, Kind = CashTransactionKind.Fee, ParentTransaction = parent, Payment = parent.Payment, PaymentId = parent.PaymentId,
            Expense = parent.Expense, ExpenseId = parent.ExpenseId, Payroll = parent.Payroll, PayrollId = parent.PayrollId, WorkerAdvance = parent.WorkerAdvance,
            WorkerAdvanceId = parent.WorkerAdvanceId, Transfer = parent.Transfer, TransferId = parent.TransferId, Cheque = parent.Cheque, ChequeId = parent.ChequeId,
            Description = "رسوم خدمة — " + parent.Description
        });
        await db.SaveChangesAsync();
        await journal.PostFee(movement, account);
        return movement;
    }

    public Task<List<CashAccount>> ActiveAccounts(CashAccountType? type = null) => db.Set<CashAccount>().AsNoTracking()
        .Where(x => x.IsActive && (type == null || x.Type == type)).OrderBy(x => x.Type).ThenByDescending(x => x.IsDefaultForCash || x.IsDefaultForBank || x.IsDefaultForVodafoneCash || x.IsDefaultForInstaPay).ThenBy(x => x.Name).ToListAsync();

    public async Task<TreasuryIndexViewModel> Index()
    {
        var accounts = await db.Set<CashAccount>().AsNoTracking().OrderBy(x => x.Type).ThenByDescending(x => x.IsActive).ThenBy(x => x.Name).ToListAsync();
        var withMovements = (await db.Set<CashTransaction>().Select(x => x.CashAccountId).Distinct().ToListAsync()).ToHashSet();
        var today = BusinessClock.Today;
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        // Limits are informational: the volume moved today / this month is compared with them (openings, fees and reversals excluded).
        var limited = accounts.Where(x => x.DailyLimit != null || x.MonthlyLimit != null).Select(x => x.Id).ToList();
        var volume = limited.Count == 0 ? [] : (await db.Set<CashTransaction>().AsNoTracking()
            .Where(x => limited.Contains(x.CashAccountId) && x.Date >= monthStart && x.Date <= today
                && x.Kind != CashTransactionKind.Opening && x.Kind != CashTransactionKind.Fee && x.Kind != CashTransactionKind.Reversal)
            .Select(x => new { x.CashAccountId, x.Date, x.Amount }).ToListAsync())
            .GroupBy(x => x.CashAccountId).ToDictionary(g => g.Key, g => (Day: g.Where(x => x.Date == today).Sum(x => Math.Abs(x.Amount)), Month: g.Sum(x => Math.Abs(x.Amount))));
        string? Warning(CashAccount a)
        {
            if (!volume.TryGetValue(a.Id, out var v)) return null;
            var parts = new List<string>();
            if (a.DailyLimit is { } d && v.Day > d) parts.Add($"تجاوز الحد اليومي: {v.Day:0.00} من {d:0.00} ج.م");
            if (a.MonthlyLimit is { } m && v.Month > m) parts.Add($"تجاوز الحد الشهري: {v.Month:0.00} من {m:0.00} ج.م");
            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }
        return new TreasuryIndexViewModel
        {
            Cheques = await ChequeExposure(),
            Accounts = accounts.Select(x => new CashAccountBalance(x.Id, x.Name, x.Type, x.BankName, x.AccountReference, x.IsActive, x.AllowNegative, x.IsDefault, x.CurrentBalance,
                x.ProviderName, x.FeePercent, x.FixedFee, x.DailyLimit, x.MonthlyLimit, !withMovements.Contains(x.Id), Warning(x))).ToList()
        };
    }

    // Cheques are NOT part of any account balance; these are informational totals for the treasury dashboard.
    public async Task<ChequeExposure> ChequeExposure()
    {
        var today = BusinessClock.Today;
        var pending = await db.Set<Cheque>().AsNoTracking().Where(x => x.Status == ChequeStatus.Pending).Select(x => new { x.Amount, x.DueDate, x.Party.Kind }).ToListAsync();
        var incoming = pending.Where(x => x.Kind == PartyKind.Customer).ToList();
        var outgoing = pending.Where(x => x.Kind != PartyKind.Customer).ToList();
        return new ChequeExposure(incoming.Sum(x => x.Amount), incoming.Count, outgoing.Sum(x => x.Amount), outgoing.Count,
            outgoing.Where(x => x.DueDate <= today).Sum(x => x.Amount), outgoing.Count(x => x.DueDate <= today));
    }

    public Task<int> Save(CashAccountFormViewModel f) => posting.Atomic(async () =>
    {
        var name = (f.Name ?? "").Trim();
        Rules.Require(name.Length is > 0 and <= 150, "اسم الحساب مطلوب (حتى ١٥٠ حرفاً)");
        Rules.Require(Enum.IsDefined(f.Type), "نوع الحساب غير صحيح");
        var reference = (f.AccountReference ?? "").Trim();
        Rules.Require(reference.Length <= 50 && !System.Text.RegularExpressions.Regex.IsMatch(reference.Replace(" ", "").Replace("-", ""), @"\d{9,}"),
            "اكتب مرجعاً مقنّعاً فقط (مثل آخر ٤ أرقام أو 010****4567). لا تسجل رقم الحساب أو البطاقة أو الهاتف كاملاً.");
        var provider = (f.ProviderName ?? "").Trim();
        Rules.Require(provider.Length <= 150, "اسم المزود حتى ١٥٠ حرفاً");
        Rules.Require(f.DailyLimit is null or (> 0 and <= 999999999) && f.MonthlyLimit is null or (> 0 and <= 999999999), "الحد اليومي والشهري يجب أن يكونا موجبين");
        Rules.Require(f.DailyLimit == null || Rules.Money(f.DailyLimit.Value) == f.DailyLimit, "الحد اليومي بمنزلتين عشريتين");
        Rules.Require(f.MonthlyLimit == null || Rules.Money(f.MonthlyLimit.Value) == f.MonthlyLimit, "الحد الشهري بمنزلتين عشريتين");
        Rules.Require(f.FeePercent is null or (>= 0 and <= 100) && f.FixedFee is null or (>= 0 and <= 999999999), "نسبة الرسوم بين ٠ و١٠٠ والرسم الثابت لا يكون سالباً");
        Rules.Require(f.FeePercent == null || Rules.Money(f.FeePercent.Value) == f.FeePercent, "نسبة الرسوم بمنزلتين عشريتين");
        Rules.Require(f.FixedFee == null || Rules.Money(f.FixedFee.Value) == f.FixedFee, "الرسم الثابت بمنزلتين عشريتين");
        Rules.Require(f.Type != CashAccountType.Cash || (f.FeePercent == null && f.FixedFee == null), "الخزنة النقدية لا تحمل رسوم خدمة");
        Rules.Require(!await db.Set<CashAccount>().AnyAsync(x => x.Name == name && x.Id != f.Id), "يوجد حساب بنفس الاسم");
        CashAccount account;
        if (f.Id == 0)
        {
            account = new CashAccount { Type = f.Type };
            db.Add(account);
        }
        else
        {
            account = await db.Set<CashAccount>().SingleAsync(x => x.Id == f.Id);
            RowVersionGuard.Apply(db, account, f.Version);
            if (account.Type != f.Type) await ChangeTypeCore(account, f.Type);
        }
        account.Name = name;
        account.BankName = f.Type == CashAccountType.Bank ? (f.BankName ?? "").Trim() : "";
        account.ProviderName = f.Type is CashAccountType.VodafoneCash or CashAccountType.InstaPay ? provider : "";
        account.AccountReference = reference;
        account.DailyLimit = f.DailyLimit;
        account.MonthlyLimit = f.MonthlyLimit;
        account.FeePercent = f.FeePercent;
        account.FixedFee = f.FixedFee;
        Rules.Require(f.AllowNegative || account.CurrentBalance >= 0, "رصيد الحساب سالب حالياً؛ لا يمكن منع السحب على المكشوف قبل تسويته");
        account.AllowNegative = f.AllowNegative;
        var wasDefault = account.IsDefault;
        Rules.Require(f.IsDefault || !wasDefault, "اختر حساباً افتراضياً آخر من نفس النوع بدلاً من إلغاء الافتراضي");
        // The first account of a type becomes its default so method forms can preselect it.
        var firstOfType = f.Id == 0 && !await db.Set<CashAccount>().AnyAsync(x => x.Type == f.Type && x.IsActive);
        if (f.IsDefault || firstOfType)
        {
            Rules.Require(account.IsActive, "الحساب الافتراضي يجب أن يكون نشطاً");
            var others = await db.Set<CashAccount>().Where(x => x.Id != account.Id && (f.Type == CashAccountType.Cash ? x.IsDefaultForCash : f.Type == CashAccountType.Bank ? x.IsDefaultForBank
                : f.Type == CashAccountType.VodafoneCash ? x.IsDefaultForVodafoneCash : x.IsDefaultForInstaPay)).ToListAsync();
            foreach (var other in others) other.SetDefaultFor(f.Type, false);
            await db.SaveChangesAsync();
        }
        account.SetDefaultFor(f.Type, f.IsDefault || firstOfType);
        await db.SaveChangesAsync();
        // Every treasury account has its own GL account; its name follows the treasury name.
        await journal.CashGl(account);
        var gl = await db.Set<Account>().SingleAsync(x => x.Id == account.LinkedAccountId);
        gl.NameAr = name.Length > 200 ? name[..200] : name;
        return account.Id;
    });

    // "تغيير نوع حساب": allowed only while the account has no movement at all (not even an opening balance).
    public Task<int> ChangeType(int id, CashAccountType newType) => posting.Atomic(async () =>
    {
        var account = await db.Set<CashAccount>().SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("الحساب غير موجود");
        await ChangeTypeCore(account, newType);
        await db.SaveChangesAsync();
        return id;
    });

    private async Task ChangeTypeCore(CashAccount account, CashAccountType newType)
    {
        Rules.Require(Enum.IsDefined(newType), "نوع الحساب غير صحيح");
        if (account.Type == newType) return;
        Rules.Require(!await db.Set<CashTransaction>().AnyAsync(x => x.CashAccountId == account.Id) && account.CurrentBalance == 0, "لا يمكن تغيير نوع حساب له حركات");
        Rules.Require(!await db.Set<BankReconciliation>().AnyAsync(x => x.CashAccountId == account.Id), "لا يمكن تغيير نوع حساب له تسوية بنكية");
        Rules.Require(!account.IsDefault, "اختر حساباً افتراضياً آخر من نفس النوع قبل تغيير نوع هذا الحساب");
        Rules.Require(!await db.Set<CashTransfer>().AnyAsync(x => x.FromAccountId == account.Id || x.ToAccountId == account.Id)
            && !await db.Set<PartyPayment>().AnyAsync(x => x.CashAccountId == account.Id), "لا يمكن تغيير نوع حساب مرتبط بعمليات");
        account.Type = newType;
        if (newType == CashAccountType.Cash) { account.FeePercent = null; account.FixedFee = null; }
        if (newType != CashAccountType.Bank) account.BankName = "";
        if (newType is not (CashAccountType.VodafoneCash or CashAccountType.InstaPay)) account.ProviderName = "";
        await db.SaveChangesAsync();
        await journal.MoveCashGl(account);
    }

    public Task<int> SetActive(int id, bool active) => posting.Atomic(async () =>
    {
        var account = (await Fresh(x => x.Id == id))!;
        if (!active)
        {
            Rules.Require(account.CurrentBalance == 0, "لا يمكن إيقاف حساب رصيده لا يساوي صفراً. حوّل الرصيد أولاً.");
            Rules.Require(!account.IsDefault, "لا يمكن إيقاف الحساب الافتراضي. اختر حساباً افتراضياً آخر أولاً.");
            Rules.Require(!await db.Set<BankReconciliation>().AnyAsync(x => x.CashAccountId == id && x.Status == ReconciliationStatus.Draft), "أنهِ أو احذف مسودة التسوية البنكية أولاً");
        }
        account.IsActive = active;
        return id;
    });

    public Task<int> AddOpening(OpeningBalanceViewModel f) => posting.Idempotent(f.RequestKey, "CashOpening",
        new { f.CashAccountId, f.Date, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Notes }, async () =>
    {
        Rules.Require(f.Amount != 0 && Math.Abs(f.Amount) <= 999999999 && Rules.Money(f.Amount) == f.Amount, "الرصيد الافتتاحي يجب ألا يكون صفراً وبمنزلتين عشريتين");
        Rules.Require(f.Date != default && f.Date <= BusinessClock.Today, "تاريخ الرصيد الافتتاحي غير صحيح");
        Rules.Require((f.Notes ?? "").Length <= 500, "الملاحظات حتى ٥٠٠ حرف");
        await periods.Require(f.Date); // TASK-052 (earlier dates are checked at the cutover date)
        var account = await Fresh(x => x.Id == f.CashAccountId);
        Rules.Require(account != null && account.IsActive, "اختر حساباً نشطاً");
        Rules.Require(!await db.Set<CashTransaction>().AnyAsync(x => x.CashAccountId == f.CashAccountId && x.Kind == CashTransactionKind.Opening
            && !db.Set<CashTransaction>().Any(r => r.ReversalOfTransactionId == x.Id)), "تم تسجيل رصيد افتتاحي لهذا الحساب بالفعل");
        var first = await db.Set<CashTransaction>().Where(x => x.CashAccountId == f.CashAccountId).OrderBy(x => x.Date).Select(x => (DateOnly?)x.Date).FirstOrDefaultAsync();
        Rules.Require(first == null || f.Date < first, $"تاريخ الرصيد الافتتاحي يجب أن يسبق أول حركة على الحساب ({first:yyyy-MM-dd})");
        var t = Post(account!, new CashTransaction { Date = f.Date, Amount = f.Amount, Kind = CashTransactionKind.Opening, Description = "رصيد افتتاحي " + f.Notes });
        await db.SaveChangesAsync();
        await journal.PostCashOpening(t, account!);
        return t.Id;
    });

    public Task<int> Transfer(CreateTransferViewModel f) => posting.Idempotent(f.RequestKey, "CashTransfer",
        new { f.Date, f.FromAccountId, f.ToAccountId, Amount = f.Amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), f.Reference, f.Notes }, async () =>
    {
        Rules.Require(f.Amount > 0, "مبلغ التحويل يجب أن يكون موجباً");
        Rules.Amount(f.Amount);
        Rules.Require(f.Date != default && f.Date <= BusinessClock.Today, "تاريخ التحويل غير صحيح");
        Rules.Require(f.FromAccountId != f.ToAccountId, "اختر حسابين مختلفين للتحويل");
        await periods.Require(f.Date); // TASK-052
        Rules.Require((f.Reference ?? "").Length <= 200 && (f.Notes ?? "").Length <= 2000, "المرجع حتى ٢٠٠ حرف والملاحظات حتى ٢٠٠٠ حرف");
        var from = await Fresh(x => x.Id == f.FromAccountId);
        var to = await Fresh(x => x.Id == f.ToAccountId);
        Rules.Require(from != null && to != null && from.IsActive && to.IsActive, "اختر حسابين نشطين");
        Rules.Require(!(from!.Type == CashAccountType.Cash && to!.Type == CashAccountType.Cash), "التحويل لا يكون بين خزنتين نقديتين؛ استخدم بنكاً أو محفظة في أحد الطرفين");
        var transfer = new CashTransfer { RequestKey = f.RequestKey, Number = await posting.Number("TRN", f.Date), Date = f.Date, FromAccountId = from.Id, ToAccountId = to!.Id,
            Amount = f.Amount, Reference = (f.Reference ?? "").Trim(), Notes = (f.Notes ?? "").Trim() };
        db.Add(transfer);
        Post(from, new CashTransaction { Date = f.Date, Amount = -f.Amount, Kind = CashTransactionKind.TransferOut, Transfer = transfer, Description = $"تحويل {transfer.Number} إلى {to.Name}" });
        Post(to, new CashTransaction { Date = f.Date, Amount = f.Amount, Kind = CashTransactionKind.TransferIn, Transfer = transfer, Description = $"تحويل {transfer.Number} من {from.Name}" });
        await db.SaveChangesAsync();
        await journal.PostTransfer(transfer);
        return transfer.Id;
    });

    public Task<int> CancelTransfer(int id, string reason) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(reason) && reason.Length <= 1000, "سبب الإلغاء مطلوب (حتى ١٠٠٠ حرف)");
        var transfer = await db.Set<CashTransfer>().SingleAsync(x => x.Id == id);
        Rules.Require(!transfer.Cancelled, "تم إلغاء التحويل بالفعل");
        await periods.RequireOriginal(transfer.Date, "التحويل " + transfer.Number); // TASK-052
        await periods.Require(BusinessClock.Today);
        transfer.Cancelled = true;
        transfer.CancellationReason = reason.Trim();
        // Take the money back out of the receiving account first, so its overdraft rule is checked.
        var legs = await db.Set<CashTransaction>().Where(x => x.TransferId == id && x.Kind != CashTransactionKind.Reversal).OrderBy(x => x.Kind).ToListAsync();
        Rules.Require(legs.Count == 2, "حركات التحويل غير مكتملة؛ راجع السجل");
        foreach (var leg in legs)
            await Reverse(leg, BusinessClock.Today, "إلغاء تحويل " + transfer.Number + ": " + reason);
        await journal.ReverseTransfer(transfer, BusinessClock.Today, reason);
        return id;
    });

    public async Task<AccountStatementViewModel?> Statement(int accountId, DateOnly? from, DateOnly? to)
    {
        var account = await db.Set<CashAccount>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == accountId);
        if (account == null) return null;
        var end = to ?? BusinessClock.Today;
        var start = from ?? new DateOnly(end.Year, end.Month, 1);
        if (start > end) (start, end) = (end, start);
        var opening = await db.Set<CashTransaction>().Where(x => x.CashAccountId == accountId && x.Date < start).SumAsync(x => x.Amount);
        var rows = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.CashAccountId == accountId && x.Date >= start && x.Date <= end).OrderBy(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Date, x.Kind, x.Description, x.Amount, x.PaymentId, x.ExpenseId, x.PayrollId, x.WorkerAdvanceId, x.TransferId, x.ChequeId, x.ReconciliationId,
                PartyId = x.Payment != null ? x.Payment.PartyId : (int?)null, PartyKind = x.Payment != null ? x.Payment.Party.Kind : (PartyKind?)null,
                Reversed = db.Set<CashTransaction>().Any(r => r.ReversalOfTransactionId == x.Id)
            }).ToListAsync();
        var running = opening;
        var model = new AccountStatementViewModel { Account = account, From = start, To = end, OpeningBalance = opening };
        foreach (var r in rows)
        {
            running += r.Amount;
            var (url, label) = Source(r.PaymentId, r.PartyId, r.PartyKind, r.ExpenseId, r.PayrollId, r.WorkerAdvanceId, r.TransferId, r.ChequeId);
            model.Rows.Add(new StatementRow(r.Id, r.Date, r.Kind, r.Description, r.Amount > 0 ? r.Amount : 0, r.Amount < 0 ? -r.Amount : 0, running, url, label, r.Reversed, r.ReconciliationId != null));
        }
        model.ClosingBalance = running;
        return model;
    }

    internal static (string? Url, string Label) Source(int? paymentId, int? partyId, PartyKind? partyKind, int? expenseId, int? payrollId, int? advanceId, int? transferId, int? chequeId) =>
        chequeId != null ? ($"/Cheques?focusId={chequeId}#cheque-{chequeId}", "شيك")
        : paymentId != null && partyId != null ? ($"/{(partyKind == PartyKind.Customer ? "Customers" : "Suppliers")}/Details/{partyId}", "سداد / تحصيل")
        : expenseId != null ? ($"/Expenses/Details/{expenseId}", "مصروف")
        : payrollId != null ? ($"/Payroll/Details/{payrollId}", "كشف أجور")
        : advanceId != null ? ("/WorkerAdvances", "سلفة")
        : transferId != null ? ($"/Treasury/Transfers?focusId={transferId}#transfer-{transferId}", "تحويل")
        : (null, "");

    public async Task<DailyCashSummaryViewModel> Daily(DateOnly date)
    {
        var rows = await db.Set<CashTransaction>().AsNoTracking().Where(x => x.Date == date)
            .Select(x => new { x.Kind, x.Amount, Account = x.CashAccount.Name, Type = x.CashAccount.Type }).ToListAsync();
        return new DailyCashSummaryViewModel
        {
            Date = date,
            Kinds = rows.GroupBy(x => x.Kind).OrderBy(x => x.Key).Select(g => new DailyKindTotal(g.Key, g.Where(x => x.Amount > 0).Sum(x => x.Amount), -g.Where(x => x.Amount < 0).Sum(x => x.Amount), g.Count())).ToList(),
            Accounts = rows.GroupBy(x => x.Account).OrderBy(x => x.Key).Select(g => new DailyAccountTotal(g.Key, g.Where(x => x.Amount > 0).Sum(x => x.Amount), -g.Where(x => x.Amount < 0).Sum(x => x.Amount))).ToList(),
            Types = rows.GroupBy(x => x.Type).OrderBy(x => x.Key).Select(g => new DailyTypeTotal(g.Key, g.Where(x => x.Amount > 0).Sum(x => x.Amount), -g.Where(x => x.Amount < 0).Sum(x => x.Amount), g.Count())).ToList()
        };
    }

    public Task<List<CashTransfer>> Transfers(int page) => db.Set<CashTransfer>().AsNoTracking().Include(x => x.FromAccount).Include(x => x.ToAccount)
        .OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync();
}
