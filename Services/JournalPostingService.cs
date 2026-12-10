using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

// TASK-051: the single entry point that turns posted business events into balanced journal entries.
// Always called INSIDE the caller's PostingService transaction; it never opens its own transaction.
// Nothing is posted while AccountingSettings.ActivatedOn is null. Once activated, operational events dated before
// ActivatedOn are rejected (the period is closed by the opening entry); opening-type events are posted at ActivatedOn.
public class JournalPostingService(ApplicationDbContext db, PostingService posting, PeriodGuard periods)
{
    public sealed record Line(int AccountId, decimal Debit, decimal Credit, int? PartyId = null, string Description = "");

    // Signed builder: positive = debit, negative = credit. Zero amounts are skipped.
    internal sealed class Lines : List<Line>
    {
        public Lines Add(int accountId, decimal signed, int? partyId = null, string description = "")
        {
            if (signed > 0) Add(new Line(accountId, signed, 0, partyId, description));
            else if (signed < 0) Add(new Line(accountId, 0, -signed, partyId, description));
            return this;
        }
    }

    // Cheap activation probe. Upgrade tests run current services against databases migrated only to an older
    // schema (no AccountingSettings table); such a database has no accounting, so nothing is posted.
    private async Task<DateOnly?> ActivatedOn() => (await db.Database.SqlQueryRaw<DateOnly?>(
        "IF OBJECT_ID(N'[dbo].[AccountingSettings]', N'U') IS NULL SELECT CAST(NULL AS date) AS [Value] ELSE SELECT [ActivatedOn] AS [Value] FROM [dbo].[AccountingSettings]").ToListAsync()).SingleOrDefault();

    public Task<AccountingSettings> Settings() => db.Set<AccountingSettings>().AsNoTracking().SingleAsync();

    private static readonly JournalSourceType[] OpeningTypes = [JournalSourceType.OpeningInventory, JournalSourceType.PartyOpening, JournalSourceType.CashOpening];

    public static JournalSourceType SourceFor(DocumentKind kind) => kind switch
    {
        DocumentKind.Sale => JournalSourceType.Sale,
        DocumentKind.Purchase => JournalSourceType.Purchase,
        DocumentKind.Sorting => JournalSourceType.Sorting,
        DocumentKind.Production => JournalSourceType.Production,
        DocumentKind.StockCount or DocumentKind.InventoryAdjustment => JournalSourceType.InventoryAdjustment,
        DocumentKind.SaleReturn => JournalSourceType.SalesReturn,
        DocumentKind.PurchaseReturn => JournalSourceType.PurchaseReturn,
        _ => JournalSourceType.OpeningInventory
    };

    // Returns null when accounting is not active; otherwise the posting date (opening-type events move to ActivatedOn).
    private async Task<(AccountingSettings Settings, DateOnly Date)?> Gate(JournalSourceType type, DateOnly date)
    {
        if (await ActivatedOn() == null) return null;
        var s = await Settings();
        if (s.ActivatedOn is not { } activated) return null;
        if (date < activated)
        {
            Rules.Require(OpeningTypes.Contains(type),
                $"المحاسبة مفعلة من {activated:yyyy/MM/dd}؛ لا يمكن تسجيل عملية بتاريخ سابق لأن أرصدتها دخلت قيد الافتتاح. سجلها بتاريخ {activated:yyyy/MM/dd} أو بعده.");
            date = activated;
        }
        // TASK-052: the (effective) posting date must be in an open fiscal period.
        await periods.Require(date);
        return (s, date);
    }

    // Validates and adds one balanced entry. Callers' SaveChanges (or PostingService) persists it.
    internal async Task<JournalEntry?> Post(JournalSourceType type, int? sourceId, DateOnly date, string description, IReadOnlyCollection<Line> lines,
        JournalEntry? reversalOf = null, JournalSourceType? originalType = null, Guid? requestKey = null, string reversalReason = "", bool periodChecked = false)
    {
        if (lines.Count == 0) return null;
        // TASK-052: every entry lands in an open fiscal period. Only the year-end closing service, which posts into the
        // last period of the year it is sealing after validating that year itself, passes periodChecked.
        if (!periodChecked) await periods.Require(date);
        foreach (var l in lines)
            Rules.Require((l.Debit > 0 && l.Credit == 0) || (l.Credit > 0 && l.Debit == 0), "كل سطر في القيد يكون مديناً أو دائناً فقط بقيمة موجبة");
        var debit = lines.Sum(x => x.Debit);
        var credit = lines.Sum(x => x.Credit);
        Rules.Require(debit == credit, $"القيد غير متوازن: المدين {debit:0.00####} والدائن {credit:0.00####}");
        var ids = lines.Select(x => x.AccountId).Distinct().ToList();
        var accounts = await db.Set<Account>().AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync();
        Rules.Require(accounts.Count == ids.Count, "حساب غير موجود في دليل الحسابات");
        var blocked = accounts.FirstOrDefault(x => !x.IsPosting || !x.IsActive);
        Rules.Require(blocked == null, $"الحساب {blocked?.Code} {blocked?.NameAr} غير نشط أو حساب تجميعي لا يقبل قيوداً. راجع ربط الحسابات في إعدادات المحاسبة.");
        var entry = new JournalEntry
        {
            Number = await posting.Number("JV", date), Date = date, SourceType = type, SourceId = sourceId, OriginalSourceType = originalType,
            Description = Trim(description, 500), ReversalOf = reversalOf, RequestKey = requestKey, ReversalReason = Trim(reversalReason, 1000)
        };
        foreach (var l in lines)
            entry.Lines.Add(new JournalLine { AccountId = l.AccountId, Debit = l.Debit, Credit = l.Credit, PartyId = l.PartyId, Description = Trim(l.Description, 500) });
        db.Add(entry);
        return entry;
    }

    private static string Trim(string? text, int max) { text = (text ?? "").Trim(); return text.Length > max ? text[..max] : text; }

    // Reverses the live automatic entry of a source. When the source predates the cutover (its effect sits in the
    // opening entry), rebuild posts the opposite of what the normal rule would have posted.
    internal async Task Reverse(JournalSourceType type, int sourceId, DateOnly date, string reason, Func<AccountingSettings, Task<Lines>> rebuild)
    {
        var gate = await Gate(JournalSourceType.Reversal, date);
        if (gate == null) return;
        var original = await db.Set<JournalEntry>().Include(x => x.Lines).SingleOrDefaultAsync(x => x.SourceType == type && x.SourceId == sourceId);
        if (original != null)
        {
            Rules.Require(original.Status == JournalStatus.Posted, "تم عكس القيد المرتبط بهذه العملية بالفعل");
            await periods.RequireOriginal(original.Date, "القيد " + original.Number);
            original.Status = JournalStatus.Reversed;
            await Post(JournalSourceType.Reversal, sourceId, gate.Value.Date, "عكس " + original.Number + ": " + reason,
                original.Lines.Select(l => new Line(l.AccountId, l.Credit, l.Debit, l.PartyId, l.Description)).ToList(), original, type, reversalReason: reason);
            return;
        }
        if (await db.Set<JournalEntry>().AnyAsync(x => x.SourceType == JournalSourceType.Reversal && x.OriginalSourceType == type && x.SourceId == sourceId))
            return;
        // A pre-cutover source sits in the opening entry dated at the cutover.
        await periods.RequireOriginal(gate.Value.Settings.ActivatedOn!.Value, "رصيد العملية (ضمن القيد الافتتاحي)");
        var lines = await rebuild(gate.Value.Settings);
        await Post(JournalSourceType.Reversal, sourceId, gate.Value.Date, "عكس عملية قبل تفعيل المحاسبة: " + reason,
            lines.Select(l => new Line(l.AccountId, l.Credit, l.Debit, l.PartyId, l.Description)).ToList(), null, type, reversalReason: reason);
    }

    // ---------------------------------------------------------------- cash / bank GL accounts

    // Creates (once) the GL account of a cash/bank account under the mapped parent. Runs even before activation.
    internal async Task<int> CashGl(CashAccount account)
    {
        if (account.LinkedAccountId is { } linked) return linked;
        var s = await Settings();
        var (parent, code) = await NextChildCode(s, account.Type);
        var gl = new Account { Code = code, NameAr = Trim(account.Name, 200), Type = AccountType.Asset, ParentId = parent.Id, IsPosting = true, IsSystem = true };
        db.Add(gl);
        await db.SaveChangesAsync();
        account.LinkedAccountId = gl.Id;
        await db.SaveChangesAsync();
        return gl.Id;
    }

    // TASK-059: each channel has its own GL parent (cash, bank, mobile wallets, InstaPay); children get parent code + 3 digits.
    private static int ParentIdFor(AccountingSettings s, CashAccountType type) => type switch
    {
        CashAccountType.Cash => s.CashParentAccountId,
        CashAccountType.Bank => s.BankParentAccountId,
        CashAccountType.VodafoneCash => s.MobileWalletsParentAccountId,
        _ => s.InstaPayParentAccountId
    };

    private async Task<(Account Parent, string Code)> NextChildCode(AccountingSettings s, CashAccountType type)
    {
        var parentId = ParentIdFor(s, type);
        var parent = await db.Set<Account>().AsNoTracking().SingleAsync(x => x.Id == parentId);
        var codes = await db.Set<Account>().Where(x => x.Code.StartsWith(parent.Code) && x.Code.Length == parent.Code.Length + 3).Select(x => x.Code).ToListAsync();
        var next = codes.Select(x => int.TryParse(x[parent.Code.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max() + 1;
        return (parent, parent.Code + next.ToString("D3"));
    }

    // "تغيير نوع حساب" for an account with no movements: its (still empty) GL account moves under the new type's parent.
    internal async Task MoveCashGl(CashAccount account)
    {
        if (account.LinkedAccountId is not { } linked) { await CashGl(account); return; }
        Rules.Require(!await db.Set<JournalLine>().AnyAsync(x => x.AccountId == linked), "حساب الأستاذ المرتبط له قيود؛ لا يمكن تغيير نوع الحساب");
        var s = await Settings();
        var (parent, code) = await NextChildCode(s, account.Type);
        var gl = await db.Set<Account>().SingleAsync(x => x.Id == linked);
        gl.ParentId = parent.Id;
        gl.Code = code;
    }

    // Creates and links the GL account of every treasury account that has none, without posting any entry (migration/startup step).
    public async Task<int> LinkMissingCashGl()
    {
        var missing = await db.Set<CashAccount>().Where(x => x.LinkedAccountId == null).OrderBy(x => x.Id).ToListAsync();
        foreach (var account in missing)
            await CashGl(account);
        return missing.Count;
    }

    private async Task<int> CashGl(int cashAccountId)
    {
        var account = await db.Set<CashAccount>().SingleAsync(x => x.Id == cashAccountId);
        return await CashGl(account);
    }

    // Legacy money rows without a treasury movement never touched a cash ledger: their counterpart is opening equity.
    private async Task<int> MoneyAccount(AccountingSettings s, int? cashAccountId, bool hasMovement) =>
        cashAccountId is { } id && hasMovement ? await CashGl(id) : s.OpeningEquityAccountId;

    // ---------------------------------------------------------------- material documents

    internal async Task<Lines> DocumentLines(AccountingSettings s, int documentId)
    {
        await db.SaveChangesAsync();
        var d = await db.Documents.AsNoTracking().SingleAsync(x => x.Id == documentId);
        var outputs = await db.Batches.Where(x => x.DocumentLine.DocumentId == documentId).SumAsync(x => x.OriginalCost);
        var lines = new Lines();
        switch (d.Kind)
        {
            case DocumentKind.Purchase:
                Rules.Require(outputs == d.Total, "تكلفة دفعات الوارد لا تساوي قيمة الفاتورة");
                lines.Add(s.InventoryAccountId, outputs, null, "مخزون " + d.Number).Add(s.PayablesAccountId, -d.Total, d.PartyId, "مورد " + d.Number);
                break;
            case DocumentKind.OpeningBalance:
                lines.Add(s.InventoryAccountId, outputs, null, "رصيد مخزون افتتاحي " + d.Number).Add(s.OpeningEquityAccountId, -outputs, null, d.Number);
                break;
            case DocumentKind.Sale:
                var cogs = await db.Set<SalesBatchAllocation>().Where(x => x.DocumentLine.DocumentId == documentId).SumAsync(x => x.Cost);
                // TASK-054: gross method. Revenue is credited at the gross value and the sale discount is debited to the
                // sales-discounts account; receivables carry the NET total (= ledger). Pre-TASK-054 sales have no discount row.
                var discount = await db.Set<DocumentCommercialTerms>().Where(x => x.DocumentId == documentId).Select(x => (decimal?)x.DiscountTotal).SingleOrDefaultAsync() ?? 0;
                lines.Add(s.ReceivablesAccountId, d.Total, d.PartyId, "عميل " + d.Number).Add(s.SalesDiscountsAccountId, discount, null, "خصم مبيعات " + d.Number)
                    .Add(s.SalesRevenueAccountId, -(d.Total + discount), null, "مبيعات " + d.Number)
                    .Add(s.CogsAccountId, cogs, null, "تكلفة مبيعات " + d.Number).Add(s.InventoryAccountId, -cogs, null, "صرف مخزون " + d.Number);
                break;
            case DocumentKind.StockCount:
            case DocumentKind.InventoryAdjustment:
                // TASK-053: losses at batch cost to the inventory-loss account, gains to the inventory-gain account.
                // Only the original movements count; the rebuild for a reversal must not net out the cancellation itself.
                var moves = await db.Set<InventoryTransaction>().Where(x => x.DocumentId == documentId && !x.IsReversal).Select(x => x.Cost).ToListAsync();
                var loss = -moves.Where(x => x < 0).Sum();
                var gain = moves.Where(x => x > 0).Sum();
                lines.Add(s.InventoryLossAccountId, loss, null, "عجز مخزون " + d.Number).Add(s.InventoryAccountId, -loss, null, "عجز مخزون " + d.Number)
                    .Add(s.InventoryAccountId, gain, null, "زيادة مخزون " + d.Number).Add(s.InventoryGainAccountId, -gain, null, "زيادة مخزون " + d.Number);
                break;
            case DocumentKind.SaleReturn:
            case DocumentKind.PurchaseReturn:
                // TASK-055. Sales return: Dr sales returns / Cr AR at the credited NET value; good goods Dr inventory / Cr COGS
                // at the saved allocation cost; damaged goods Dr inventory loss / Cr COGS (their cost leaves COGS as a loss).
                // Purchase return: Dr AP at the debited NET value / Cr inventory at the batch cost removed; any difference
                // goes to the purchase-returns account. An optional refund is part of the same entry (AR or AP vs cash/bank).
                var header = await db.Set<DocumentReturn>().AsNoTracking().SingleAsync(x => x.DocumentId == documentId);
                var refundGl = header.RefundAmount > 0 ? await MoneyAccount(s, header.RefundCashAccountId, header.RefundTransactionId != null) : 0;
                if (d.Kind == DocumentKind.SaleReturn)
                {
                    var costs = await db.Set<DocumentReturnLine>().Where(x => x.DocumentLine.DocumentId == documentId).Select(x => new { x.Condition, x.Cost }).ToListAsync();
                    var good = costs.Where(x => x.Condition == ReturnCondition.Good).Sum(x => x.Cost);
                    var damaged = costs.Where(x => x.Condition == ReturnCondition.Damaged).Sum(x => x.Cost);
                    lines.Add(s.SalesReturnsAccountId, d.Total, null, "مرتجع مبيعات " + d.Number).Add(s.ReceivablesAccountId, -d.Total, d.PartyId, "عميل " + d.Number)
                        .Add(s.InventoryAccountId, good, null, "إرجاع للمخزون " + d.Number).Add(s.CogsAccountId, -good, null, "تكلفة مرتجع " + d.Number)
                        .Add(s.InventoryLossAccountId, damaged, null, "مرتجع تالف " + d.Number).Add(s.CogsAccountId, -damaged, null, "تكلفة مرتجع تالف " + d.Number)
                        .Add(s.ReceivablesAccountId, header.RefundAmount, d.PartyId, "رد نقدية " + d.Number).Add(refundGl, -header.RefundAmount, null, "رد نقدية " + d.Number);
                }
                else
                {
                    var removed = -await db.Set<InventoryTransaction>().Where(x => x.DocumentId == documentId && !x.IsReversal).SumAsync(x => x.Cost);
                    lines.Add(s.PayablesAccountId, d.Total, d.PartyId, "مورد " + d.Number).Add(s.InventoryAccountId, -removed, null, "مرتجع مشتريات " + d.Number)
                        .Add(s.PurchaseReturnsAccountId, removed - d.Total, null, "فرق تكلفة مرتجع " + d.Number)
                        .Add(refundGl, header.RefundAmount, null, "استرداد " + d.Number).Add(s.PayablesAccountId, -header.RefundAmount, d.PartyId, "استرداد " + d.Number);
                }
                break;
            default:
                // Sorting / production: value moves between batches; discarded waste carries zero value, so the inventory
                // lines net exactly to the operation's direct cost, credited to the direct-production clearing account.
                var inputs = await db.Set<TransformationInput>().Where(x => x.DocumentId == documentId).SumAsync(x => x.Cost);
                Rules.Require(outputs == inputs + d.DirectCost, "تكلفة المخرجات لا تساوي تكلفة المدخلات والتشغيل");
                lines.Add(s.InventoryAccountId, outputs, null, "مخرجات " + d.Number).Add(s.InventoryAccountId, -inputs, null, "مدخلات " + d.Number)
                    .Add(s.DirectProductionClearingAccountId, -d.DirectCost, null, "تكلفة تشغيل مباشرة " + d.Number);
                break;
        }
        return lines;
    }

    public async Task PostDocument(MaterialDocument document)
    {
        var type = SourceFor(document.Kind);
        var gate = await Gate(type, document.Date);
        if (gate == null) return;
        var lines = await DocumentLines(gate.Value.Settings, document.Id);
        await Post(type, document.Id, gate.Value.Date, Labels.Journal(type) + " " + document.Number, lines);
    }

    public Task ReverseDocument(MaterialDocument document, DateOnly date, string reason) =>
        Reverse(SourceFor(document.Kind), document.Id, date, "إلغاء " + document.Number + ": " + reason, s => DocumentLines(s, document.Id));

    // ---------------------------------------------------------------- party payments and cheques

    private async Task<Lines> PaymentLines(AccountingSettings s, PartyPayment p, PartyKind kind)
    {
        var hasMovement = await db.Set<CashTransaction>().AnyAsync(x => x.PaymentId == p.Id && x.Kind != CashTransactionKind.Reversal);
        var money = await MoneyAccount(s, p.CashAccountId, hasMovement);
        var lines = new Lines();
        return kind == PartyKind.Customer
            ? lines.Add(money, p.Amount, null, "تحصيل").Add(s.ReceivablesAccountId, -p.Amount, p.PartyId, "تحصيل من عميل")
            : lines.Add(s.PayablesAccountId, p.Amount, p.PartyId, "سداد لمورد").Add(money, -p.Amount, null, "سداد");
    }

    // Called by LedgerService.Record (direct payment, payment at invoice time, or cheque cashing).
    public async Task PostPayment(PartyPayment p, Party party, Cheque? cheque)
    {
        var type = cheque != null ? JournalSourceType.Cheque : JournalSourceType.Payment;
        var gate = await Gate(type, p.Date);
        if (gate == null) return;
        await db.SaveChangesAsync();
        var lines = await PaymentLines(gate.Value.Settings, p, party.Kind);
        var what = cheque != null ? "صرف شيك " + cheque.Number : party.Kind == PartyKind.Customer ? "تحصيل من" : "سداد إلى";
        await Post(type, cheque?.Id ?? p.Id, gate.Value.Date, what + " " + party.Name, lines);
    }

    public async Task ReversePayment(PartyPayment p, DateOnly date, string reason)
    {
        var kind = await db.Parties.Where(x => x.Id == p.PartyId).Select(x => x.Kind).SingleAsync();
        await Reverse(JournalSourceType.Payment, p.Id, date, reason, s => PaymentLines(s, p, kind));
    }

    // ---------------------------------------------------------------- expenses

    private async Task<Lines> ExpenseLines(AccountingSettings s, Expense e)
    {
        var debit = e.AccountingTreatment switch
        {
            ExpenseAccountingTreatment.DirectProduction => s.DirectProductionClearingAccountId,
            ExpenseAccountingTreatment.SharedProductionOverhead => s.ProductionOverheadAccountId,
            _ => await db.Set<ExpenseCategoryAccount>().Where(x => x.ExpenseCategoryId == e.ExpenseCategoryId).Select(x => (int?)x.AccountId).SingleOrDefaultAsync() ?? s.PeriodOperatingExpenseAccountId
        };
        var hasMovement = await db.Set<CashTransaction>().AnyAsync(x => x.ExpenseId == e.Id && x.Kind != CashTransactionKind.Reversal);
        return new Lines().Add(debit, e.Amount, null, e.Description).Add(await MoneyAccount(s, e.PaidFromAccountId, hasMovement), -e.Amount, null, e.Description);
    }

    public async Task PostExpense(Expense e)
    {
        var gate = await Gate(JournalSourceType.Expense, e.Date);
        if (gate == null) return;
        await db.SaveChangesAsync();
        await Post(JournalSourceType.Expense, e.Id, gate.Value.Date, "مصروف: " + e.Description, await ExpenseLines(gate.Value.Settings, e));
    }

    public Task ReverseExpense(Expense e, DateOnly date, string reason) => Reverse(JournalSourceType.Expense, e.Id, date, reason, s => ExpenseLines(s, e));

    // ---------------------------------------------------------------- workers

    private async Task<Lines> AdvanceLines(AccountingSettings s, WorkerAdvance a)
    {
        var hasMovement = await db.Set<CashTransaction>().AnyAsync(x => x.WorkerAdvanceId == a.Id && x.Kind != CashTransactionKind.Reversal);
        return new Lines().Add(s.EmployeeAdvancesAccountId, a.Amount, null, "سلفة عامل").Add(await MoneyAccount(s, a.PaidFromAccountId, hasMovement), -a.Amount, null, "سلفة عامل");
    }

    public async Task PostAdvance(WorkerAdvance a, string workerName)
    {
        var gate = await Gate(JournalSourceType.Advance, a.Date);
        if (gate == null) return;
        await db.SaveChangesAsync();
        await Post(JournalSourceType.Advance, a.Id, gate.Value.Date, "سلفة " + workerName, await AdvanceLines(gate.Value.Settings, a));
    }

    public Task ReverseAdvance(WorkerAdvance a, DateOnly date, string reason) => Reverse(JournalSourceType.Advance, a.Id, date, reason, s => AdvanceLines(s, a));

    // Finalizing accrues the sheet: wages and overtime expense, advance deductions recovered, net owed to workers.
    public async Task PostPayrollAccrual(Payroll p, DateOnly date)
    {
        var gate = await Gate(JournalSourceType.PayrollAccrual, date);
        if (gate == null) return;
        var s = gate.Value.Settings;
        var net = p.Lines.Sum(x => x.Net);
        var advances = p.Lines.Sum(x => x.AdvanceDeduction);
        var overtime = p.Lines.Sum(x => x.Overtime);
        var lines = new Lines().Add(s.SalariesExpenseAccountId, net + advances - overtime, null, "أجور " + p.Number).Add(s.OvertimeExpenseAccountId, overtime, null, "إضافي " + p.Number)
            .Add(s.EmployeeAdvancesAccountId, -advances, null, "خصم سلف " + p.Number).Add(s.SalariesPayableAccountId, -net, null, "أجور مستحقة " + p.Number);
        await Post(JournalSourceType.PayrollAccrual, p.Id, gate.Value.Date, "استحقاق أجور " + p.Number, lines);
    }

    public async Task PostPayrollPayment(Payroll p, CashAccount account, DateOnly date)
    {
        var gate = await Gate(JournalSourceType.PayrollPayment, date);
        if (gate == null) return;
        var net = p.Lines.Sum(x => x.Net);
        var lines = new Lines().Add(gate.Value.Settings.SalariesPayableAccountId, net, null, "صرف أجور " + p.Number).Add(await CashGl(account), -net, null, "صرف أجور " + p.Number);
        await Post(JournalSourceType.PayrollPayment, p.Id, gate.Value.Date, "صرف أجور " + p.Number, lines);
    }

    // ---------------------------------------------------------------- treasury

    // TASK-059 service fee: Dr bank-fees expense / Cr the account's GL account.
    private async Task<Lines> FeeLines(AccountingSettings s, CashTransaction fee)
    {
        var amount = Math.Abs(fee.Amount);
        return new Lines().Add(s.BankFeesAccountId, amount, null, "رسوم خدمة").Add(await CashGl(fee.CashAccountId), -amount, null, "رسوم خدمة");
    }

    public async Task PostFee(CashTransaction fee, CashAccount account)
    {
        var gate = await Gate(JournalSourceType.TreasuryFee, fee.Date);
        if (gate == null) return;
        await db.SaveChangesAsync();
        await Post(JournalSourceType.TreasuryFee, fee.Id, gate.Value.Date, "رسوم خدمة " + account.Name, await FeeLines(gate.Value.Settings, fee));
    }

    public Task ReverseFee(CashTransaction fee, DateOnly date, string reason) => Reverse(JournalSourceType.TreasuryFee, fee.Id, date, "عكس رسوم خدمة: " + reason, s => FeeLines(s, fee));

    private async Task<Lines> TransferLines(CashTransfer t) => new Lines()
        .Add(await CashGl(t.ToAccountId), t.Amount, null, "تحويل " + t.Number).Add(await CashGl(t.FromAccountId), -t.Amount, null, "تحويل " + t.Number);

    public async Task PostTransfer(CashTransfer t)
    {
        var gate = await Gate(JournalSourceType.Transfer, t.Date);
        if (gate == null) return;
        await db.SaveChangesAsync();
        await Post(JournalSourceType.Transfer, t.Id, gate.Value.Date, "تحويل " + t.Number, await TransferLines(t));
    }

    public Task ReverseTransfer(CashTransfer t, DateOnly date, string reason) => Reverse(JournalSourceType.Transfer, t.Id, date, "إلغاء تحويل " + t.Number + ": " + reason, _ => TransferLines(t));

    public async Task PostCashOpening(CashTransaction t, CashAccount account)
    {
        var gate = await Gate(JournalSourceType.CashOpening, t.Date);
        if (gate == null) return;
        await db.SaveChangesAsync();
        var lines = new Lines().Add(await CashGl(account), t.Amount, null, "رصيد افتتاحي").Add(gate.Value.Settings.OpeningEquityAccountId, -t.Amount, null, account.Name);
        await Post(JournalSourceType.CashOpening, t.Id, gate.Value.Date, "رصيد افتتاحي " + account.Name, lines);
    }

    // Customer / supplier created with an opening balance after activation.
    public async Task PostPartyOpening(Party party, decimal amount, DateOnly date)
    {
        if (amount == 0) return;
        var gate = await Gate(JournalSourceType.PartyOpening, date);
        if (gate == null) return;
        var s = gate.Value.Settings;
        var control = party.Kind == PartyKind.Customer ? s.ReceivablesAccountId : s.PayablesAccountId;
        var signed = party.Kind == PartyKind.Customer ? amount : -amount;
        var lines = new Lines().Add(control, signed, party.Id, "رصيد افتتاحي").Add(s.OpeningEquityAccountId, -signed, null, party.Name);
        await Post(JournalSourceType.PartyOpening, party.Id, gate.Value.Date, "رصيد افتتاحي " + party.Name, lines);
    }
}
