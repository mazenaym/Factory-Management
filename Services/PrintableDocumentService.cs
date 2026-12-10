using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-058: builds the data of every official document from the same tables the screens use.
// Customer / supplier documents never include internal cost, COGS, allocations or profit.
public class PrintableDocumentService(ApplicationDbContext db)
{
    private const string FormatMoney = "#,##0.00", FormatKg = "#,##0.000";
    private static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
    public static string Money(decimal v) => v.ToString(FormatMoney, Inv);
    public static string Kg(decimal v) => v.ToString(FormatKg, Inv);
    public static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", Inv);

    public Task<PrintableDocument> Build(string type, int id, PrintOptions? options = null)
    {
        options ??= new PrintOptions();
        return type switch
        {
            PrintTypes.SaleInvoice => Trade(id, DocumentKind.Sale, options),
            PrintTypes.PurchaseReceipt => Trade(id, DocumentKind.Purchase, options),
            PrintTypes.SaleReturn => Trade(id, DocumentKind.SaleReturn, options),
            PrintTypes.PurchaseReturn => Trade(id, DocumentKind.PurchaseReturn, options),
            PrintTypes.Payment => PaymentVoucher(id, options, cheque: false),
            PrintTypes.Cheque => PaymentVoucher(id, options, cheque: true),
            PrintTypes.Expense => ExpenseVoucher(id),
            PrintTypes.Statement => Statement(id, options),
            PrintTypes.Production => Transformation(id, DocumentKind.Production, options),
            PrintTypes.Sorting => Transformation(id, DocumentKind.Sorting, options),
            PrintTypes.PayrollSheet => PayrollSheet(id),
            PrintTypes.PayrollSlip => PayrollSlip(id, options),
            PrintTypes.Quotation => Order(id, OrderKind.Quotation),
            PrintTypes.SalesOrder => Order(id, OrderKind.SalesOrder),
            PrintTypes.PurchaseOrder => Order(id, OrderKind.PurchaseOrder),
            _ => throw new BusinessException("نوع المستند غير مدعوم")
        };
    }

    private static List<PrintPair> PartyInfo(string label, Party? party)
    {
        var info = new List<PrintPair> { new(label, party?.Name ?? "—") };
        if (!string.IsNullOrWhiteSpace(party?.Phone)) info.Add(new("الهاتف", party!.Phone));
        if (!string.IsNullOrWhiteSpace(party?.Address)) info.Add(new("العنوان", party!.Address));
        return info;
    }

    // ---------- sale invoice, purchase receiving note, return notes ----------
    private async Task<PrintableDocument> Trade(int id, DocumentKind kind, PrintOptions o)
    {
        var d = await db.Documents.AsNoTracking().AsSplitQuery().Include(x => x.Party).Include(x => x.Lines).ThenInclude(x => x.Item).SingleOrDefaultAsync(x => x.Id == id && x.Kind == kind)
            ?? throw new BusinessException("المستند غير موجود");
        var lineIds = d.Lines.Select(x => x.Id).ToList();
        var commercial = await db.Set<DocumentLineCommercial>().AsNoTracking().Where(x => lineIds.Contains(x.DocumentLineId)).ToDictionaryAsync(x => x.DocumentLineId);
        var terms = await db.Set<DocumentCommercialTerms>().AsNoTracking().Include(x => x.PaymentTerm).SingleOrDefaultAsync(x => x.DocumentId == id);
        var (type, title, partyLabel) = kind switch
        {
            DocumentKind.Sale => (PrintTypes.SaleInvoice, "فاتورة بيع", "العميل"),
            DocumentKind.Purchase => (PrintTypes.PurchaseReceipt, "فاتورة شراء / إذن استلام", "المورد"),
            DocumentKind.SaleReturn => (PrintTypes.SaleReturn, "إشعار دائن — مرتجع مبيعات", "العميل"),
            _ => (PrintTypes.PurchaseReturn, "إشعار مدين — مرتجع مشتريات", "المورد")
        };
        var doc = new PrintableDocument
        {
            Type = type, SourceId = id, Title = title, Number = d.Number, Date = d.Date, Notes = d.Notes,
            Cancelled = d.Status == DocumentStatus.Cancelled, CancelReason = d.CancellationReason, Info = PartyInfo(partyLabel, d.Party),
            ShowTerms = kind is DocumentKind.Sale or DocumentKind.Purchase,
            Signatures = kind == DocumentKind.Purchase ? ["المورد", "أمين المخزن", "المحاسب"] : kind == DocumentKind.Sale ? ["المستلم", "المحاسب", "المدير"] : ["الطرف", "المحاسب", "المدير"]
        };
        if (kind is DocumentKind.SaleReturn or DocumentKind.PurchaseReturn)
        {
            var ret = await db.Set<DocumentReturn>().AsNoTracking().Include(x => x.OriginalDocument).SingleOrDefaultAsync(x => x.DocumentId == id);
            if (ret != null)
            {
                doc.Info.Add(new("المستند الأصلي", ret.OriginalDocument.Number));
                doc.Info.Add(new("سبب المرتجع", ReasonLabel(ret.Reason) + (string.IsNullOrWhiteSpace(ret.ReasonText) ? "" : " — " + ret.ReasonText)));
            }
        }
        if (terms != null && kind is DocumentKind.Sale or DocumentKind.Purchase)
        {
            doc.Info.Add(new("شروط السداد", terms.PaymentTerm?.Name ?? "نقدي"));
            if (terms.DueDate != d.Date) doc.Info.Add(new("تاريخ الاستحقاق", Day(terms.DueDate)));
        }
        decimal gross = 0, discount = 0;
        var table = new PrintTable { Title = "البنود", Headers = ["م", "الصنف", "الكمية (كجم)", "السعر / كجم", "الإجمالي", "الخصم", "الصافي"], Widths = [0.6f, 3.2f, 1.5f, 1.4f, 1.5f, 1.2f, 1.6f] };
        var n = 0;
        foreach (var l in d.Lines.OrderBy(x => x.Id))
        {
            commercial.TryGetValue(l.Id, out var c);
            var lineGross = c?.GrossTotal ?? l.Total;
            var lineDiscount = c == null ? 0 : c.DiscountAmount + c.DocumentDiscountShare;
            gross += lineGross; discount += lineDiscount;
            table.Rows.Add([(++n).ToString(), l.Item.Name, Kg(l.Quantity), Money(l.UnitPrice), Money(lineGross), Money(lineDiscount), Money(l.Total)]);
        }
        doc.Tables.Add(table);
        doc.Totals.Add(new("الإجمالي قبل الخصم", Money(gross)));
        if (discount > 0) doc.Totals.Add(new("إجمالي الخصم", Money(discount)));
        doc.Totals.Add(new("الصافي المستحق", Money(d.Total)));
        doc.Amount = d.Total;
        doc.AmountInWords = ArabicNumberToWords.Egp(d.Total);
        return doc;
    }

    private static string ReasonLabel(ReturnReason r) => r switch
    {
        ReturnReason.QualityIssue => "مشكلة جودة", ReturnReason.WrongItem => "صنف خاطئ", ReturnReason.Excess => "كمية زائدة", ReturnReason.DamagedInTransit => "تلف أثناء النقل",
        ReturnReason.CustomerRequest => "طلب الطرف", ReturnReason.PriceDispute => "خلاف على السعر", _ => "أخرى"
    };

    private static string MethodLabel(PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "نقدي", PaymentMethod.BankTransfer => "تحويل بنكي", PaymentMethod.Cheque => "شيك", PaymentMethod.VodafoneCash => "فودافون كاش", PaymentMethod.InstaPay => "إنستا باي", _ => "أخرى"
    };

    // ---------- سند قبض / سند صرف (payment, cashed cheque) ----------
    // For type "cheque" the id is the cheque id and the voucher is the payment created when the cheque was cashed.
    private async Task<PrintableDocument> PaymentVoucher(int id, PrintOptions o, bool cheque)
    {
        Cheque? chq = null;
        var paymentId = id;
        if (cheque)
        {
            chq = await db.Set<Cheque>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("الشيك غير موجود");
            Rules.Require(chq.PaymentId.HasValue, "الشيك لم يُصرف بعد؛ لا يوجد سند لطباعته.");
            paymentId = chq.PaymentId!.Value;
        }
        var p = await db.Set<PartyPayment>().AsNoTracking().Include(x => x.Party).Include(x => x.CashAccount).Include(x => x.Document).SingleOrDefaultAsync(x => x.Id == paymentId)
            ?? throw new BusinessException("السداد غير موجود");
        chq ??= await db.Set<Cheque>().AsNoTracking().FirstOrDefaultAsync(x => x.PaymentId == p.Id);
        var receipt = p.Party.Kind == PartyKind.Customer;
        var reason = "";
        if (p.Cancelled)
        {
            var cancel = await db.Set<LedgerEntry>().AsNoTracking().Where(x => x.PaymentId == p.Id && x.Amount > 0).OrderByDescending(x => x.Id).Select(x => x.Description).FirstOrDefaultAsync();
            reason = (cancel ?? "").Replace("إلغاء سداد:", "").Trim();
            if (reason.Length == 0) reason = "تم إلغاء السداد";
        }
        var doc = new PrintableDocument
        {
            Type = cheque ? PrintTypes.Cheque : PrintTypes.Payment, SourceId = id, Title = receipt ? "سند قبض" : "سند صرف",
            Number = (receipt ? "RCT-" : "PMT-") + p.Date.Year + "-" + p.Id.ToString("D6"), Date = p.Date, Notes = p.Notes,
            Cancelled = p.Cancelled, CancelReason = reason, Amount = p.Amount, AmountInWords = ArabicNumberToWords.Egp(p.Amount),
            Signatures = receipt ? ["المستلم (أمين الخزنة)", "المحاسب", "المدفوع منه"] : ["المستلم", "أمين الخزنة", "المدير"],
            Thermal = o.Thermal
        };
        doc.Info.AddRange(PartyInfo(receipt ? "استلمنا من السيد / السادة" : "صرفنا للسيد / السادة", p.Party));
        doc.Info.Add(new("طريقة السداد", MethodLabel(p.Method)));
        if (p.CashAccount != null) doc.Info.Add(new(receipt ? "الخزنة / البنك المستلم" : "الخزنة / البنك المصروف منه", p.CashAccount.Name));
        if (chq != null)
        {
            doc.Info.Add(new("رقم الشيك", chq.Number));
            doc.Info.Add(new("البنك", chq.Bank));
            doc.Info.Add(new("تاريخ الاستحقاق", Day(chq.DueDate)));
        }
        if (!string.IsNullOrWhiteSpace(p.Reference)) doc.Info.Add(new("المرجع", p.Reference));
        if (p.Document != null) doc.Info.Add(new("مقابل المستند", p.Document.Number));
        doc.Totals.Add(new("المبلغ", Money(p.Amount)));
        return doc;
    }

    // ---------- سند صرف مصروف ----------
    private async Task<PrintableDocument> ExpenseVoucher(int id)
    {
        var e = await db.Set<Expense>().AsNoTracking().IgnoreAutoIncludes().Include(x => x.ExpenseCategory).Include(x => x.PaidFromAccount).Include(x => x.Correction).SingleOrDefaultAsync(x => x.Id == id)
            ?? throw new BusinessException("المصروف غير موجود");
        var doc = new PrintableDocument
        {
            Type = PrintTypes.Expense, SourceId = id, Title = "سند صرف — مصروف", Number = "EXP-" + e.Date.Year + "-" + e.Id.ToString("D6"), Date = e.Date, Notes = e.Notes,
            Cancelled = e.Correction != null, CancelReason = e.Correction?.Reason ?? "", Amount = e.Amount, AmountInWords = ArabicNumberToWords.Egp(e.Amount),
            Signatures = ["المستلم", "أمين الخزنة", "المدير"]
        };
        doc.Info.Add(new("فئة المصروف", e.ExpenseCategory.Name));
        doc.Info.Add(new("البيان", e.Description));
        doc.Info.Add(new("طريقة السداد", MethodLabel(e.Method)));
        if (e.PaidFromAccount != null) doc.Info.Add(new("المصروف من", e.PaidFromAccount.Name));
        if (!string.IsNullOrWhiteSpace(e.Reference)) doc.Info.Add(new("المرجع", e.Reference));
        doc.Totals.Add(new("المبلغ", Money(e.Amount)));
        return doc;
    }

    // ---------- كشف حساب عميل / مورد ----------
    private async Task<PrintableDocument> Statement(int partyId, PrintOptions o)
    {
        var party = await db.Parties.AsNoTracking().SingleOrDefaultAsync(x => x.Id == partyId) ?? throw new BusinessException("الطرف غير موجود");
        var from = o.From ?? DateOnly.MinValue; // no start date = the whole account history
        var to = o.To ?? BusinessClock.Today;
        Rules.Require(from <= to, "تاريخ البداية بعد تاريخ النهاية");
        var supplier = party.Kind == PartyKind.Supplier;
        var opening = await db.Set<LedgerEntry>().AsNoTracking().Where(x => x.PartyId == partyId && x.Date < from).SumAsync(x => (decimal?)x.Amount) ?? 0;
        var entries = await db.Set<LedgerEntry>().AsNoTracking().Include(x => x.Document).Where(x => x.PartyId == partyId && x.Date >= from && x.Date <= to).OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
        var table = new PrintTable { Title = "الحركات", Headers = ["التاريخ", "البيان", supplier ? "مشتريات" : "مدين (مبيعات)", supplier ? "مدفوع / تسوية" : "دائن (تحصيل)", "الرصيد"], Widths = [1.4f, 4f, 1.6f, 1.6f, 1.7f] };
        var balance = opening;
        table.Rows.Add(["", "رصيد سابق", "", "", Money(balance)]);
        decimal debit = 0, credit = 0;
        foreach (var e in entries)
        {
            balance += e.Amount;
            if (e.Amount >= 0) debit += e.Amount; else credit += -e.Amount;
            var text = (e.Document?.Number is { } num ? num + " — " : "") + e.Description;
            table.Rows.Add([Day(e.Date), text.Trim(' ', '—'), e.Amount >= 0 ? Money(e.Amount) : "", e.Amount < 0 ? Money(-e.Amount) : "", Money(balance)]);
        }
        table.Footer = ["", "الإجمالي", Money(debit), Money(credit), Money(balance)];
        var doc = new PrintableDocument { Type = PrintTypes.Statement, SourceId = partyId, Title = supplier ? "كشف حساب مورد" : "كشف حساب عميل", Number = "STM-" + party.Id.ToString("D5") + "-" + to.ToString("yyyyMMdd"), Date = to, Signatures = ["الطرف", "المحاسب"] };
        doc.Info.AddRange(PartyInfo(supplier ? "المورد" : "العميل", party));
        doc.Info.Add(new("الفترة", (o.From.HasValue ? Day(from) : "من البداية") + " إلى " + Day(to)));
        doc.Tables.Add(table);
        doc.Totals.Add(new("الرصيد السابق", Money(opening)));
        doc.Totals.Add(new(supplier ? "إجمالي المشتريات" : "إجمالي المدين", Money(debit)));
        doc.Totals.Add(new(supplier ? "إجمالي المدفوع" : "إجمالي الدائن", Money(credit)));
        doc.Totals.Add(new(balance >= 0 ? (supplier ? "الرصيد المستحق للمورد" : "الرصيد المستحق على العميل") : "الرصيد لصالح الطرف", Money(Math.Abs(balance))));
        doc.Amount = Math.Abs(balance);
        doc.AmountInWords = ArabicNumberToWords.Egp(Math.Abs(balance));
        return doc;
    }

    // ---------- أمر تشغيل / تقرير فرز وتصنيع ----------
    private async Task<PrintableDocument> Transformation(int id, DocumentKind kind, PrintOptions o)
    {
        var d = await db.Documents.AsNoTracking().AsSplitQuery().Include(x => x.Party).Include(x => x.ProductionStage).Include(x => x.Lines).ThenInclude(x => x.Item)
            .Include(x => x.Inputs).ThenInclude(x => x.Batch).ThenInclude(x => x.Item).SingleOrDefaultAsync(x => x.Id == id && x.Kind == kind) ?? throw new BusinessException("المستند غير موجود");
        var doc = new PrintableDocument
        {
            Type = kind == DocumentKind.Production ? PrintTypes.Production : PrintTypes.Sorting, SourceId = id, Title = kind == DocumentKind.Production ? "أمر تشغيل / تقرير تصنيع" : "تقرير فرز",
            Number = d.Number, Date = d.Date, Notes = d.Notes, Cancelled = d.Status == DocumentStatus.Cancelled, CancelReason = d.CancellationReason,
            Signatures = ["مسؤول التشغيل", "أمين المخزن", "المدير"], Internal = o.IncludeCost
        };
        if (d.ProductionStage != null) doc.Info.Add(new("المرحلة", d.ProductionStage.Name));
        if (d.Party != null) doc.Info.Add(new("الطرف", d.Party.Name));
        var inputs = new PrintTable { Title = "المدخلات", Headers = ["م", "الدفعة", "الصنف", "الكمية (كجم)"], Widths = [0.6f, 2.2f, 3.2f, 1.6f] };
        var n = 0;
        foreach (var i in d.Inputs.OrderBy(x => x.Id)) inputs.Rows.Add([(++n).ToString(), i.Batch.Number, i.Batch.Item.Name, Kg(i.Quantity)]);
        inputs.Footer = ["", "", "الإجمالي", Kg(d.Inputs.Sum(x => x.Quantity))];
        var outputs = new PrintTable { Title = "المخرجات", Headers = ["م", "الصنف", "الكمية (كجم)"], Widths = [0.6f, 4f, 1.6f] };
        n = 0;
        foreach (var l in d.Lines.OrderBy(x => x.Id)) outputs.Rows.Add([(++n).ToString(), l.Item.Name, Kg(l.Quantity)]);
        outputs.Footer = ["", "الإجمالي", Kg(d.Lines.Sum(x => x.Quantity))];
        doc.Tables.Add(inputs);
        doc.Tables.Add(outputs);
        var good = d.Lines.Where(x => x.Item.Stage != MaterialStage.SellableWaste).Sum(x => x.Quantity);
        var sellableWaste = d.Lines.Where(x => x.Item.Stage == MaterialStage.SellableWaste).Sum(x => x.Quantity);
        doc.Totals.Add(new("إجمالي المدخلات (كجم)", Kg(d.InputKg)));
        doc.Totals.Add(new("إجمالي المخرجات (كجم)", Kg(d.OutputKg)));
        doc.Totals.Add(new("الهالك المستبعد (كجم)", Kg(d.WasteKg)));
        if (sellableWaste > 0) doc.Totals.Add(new("هالك قابل للبيع (كجم)", Kg(sellableWaste)));
        doc.Totals.Add(new("نسبة الناتج الجيد %", (d.InputKg == 0 ? 0 : good / d.InputKg * 100).ToString("#,##0.00", Inv)));
        if (!string.IsNullOrWhiteSpace(d.WasteReason)) doc.Info.Add(new("سبب الهالك", d.WasteReason));
        if (o.IncludeCost)
        {
            var cost = new PrintTable { Title = "بنود التكلفة — للاستخدام الداخلي فقط", Internal = true, Headers = ["البند", "القيمة (ج.م)"], Widths = [4f, 2f] };
            cost.Rows.Add(["تكلفة المواد المدخلة", Money(d.Inputs.Sum(x => x.Cost))]);
            cost.Rows.Add(["تكلفة التشغيل المباشرة", Money(d.DirectCost)]);
            cost.Rows.Add(["إجمالي التكلفة", Money(d.Total)]);
            cost.Rows.Add(["تكلفة الكجم من الناتج", d.CostPerKg.ToString("#,##0.000000", Inv)]);
            doc.Tables.Add(cost);
        }
        return doc;
    }

    // ---------- كشف مرتب / إيصال استلام راتب ----------
    private async Task<PrintableDocument> PayrollSheet(int id)
    {
        var p = await db.Set<Payroll>().AsNoTracking().Include(x => x.Lines).ThenInclude(x => x.Worker).SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("كشف الأجور غير موجود");
        var doc = new PrintableDocument { Type = PrintTypes.PayrollSheet, SourceId = id, Title = "كشف مرتبات", Number = p.Number, Date = p.PaidDate ?? p.End, Signatures = ["المحاسب", "المدير", "المراجع"] };
        doc.Info.Add(new("الفترة", Day(p.Start) + " إلى " + Day(p.End)));
        doc.Info.Add(new("الحالة", p.Status switch { PayrollStatus.Draft => "مسودة", PayrollStatus.Finalized => "معتمد", _ => "مدفوع" }));
        var t = new PrintTable { Title = "العمال", Headers = ["م", "العامل", "حضور", "غياب", "الأساسي", "إضافي", "خصم غياب", "سلف", "تسوية", "الصافي"], Widths = [0.5f, 2.4f, 0.8f, 0.8f, 1.3f, 1.1f, 1.2f, 1.1f, 1.1f, 1.4f] };
        var n = 0;
        foreach (var l in p.Lines.OrderBy(x => x.Worker.Name))
            t.Rows.Add([(++n).ToString(), l.Worker.Name, l.PresentDays.ToString(), l.AbsentDays.ToString(), Money(l.BaseWage), Money(l.Overtime), Money(l.AbsenceDeduction), Money(l.AdvanceDeduction), Money(l.Adjustment), Money(l.Net)]);
        t.Footer = ["", "الإجمالي", "", "", Money(p.Lines.Sum(x => x.BaseWage)), Money(p.Lines.Sum(x => x.Overtime)), Money(p.Lines.Sum(x => x.AbsenceDeduction)), Money(p.Lines.Sum(x => x.AdvanceDeduction)), Money(p.Lines.Sum(x => x.Adjustment)), Money(p.Lines.Sum(x => x.Net))];
        doc.Tables.Add(t);
        var net = p.Lines.Sum(x => x.Net);
        doc.Totals.Add(new("صافي المرتبات", Money(net)));
        doc.Amount = net;
        doc.AmountInWords = ArabicNumberToWords.Egp(Math.Max(0, net));
        return doc;
    }

    private async Task<PrintableDocument> PayrollSlip(int payrollId, PrintOptions o)
    {
        Rules.Require(o.LineId.HasValue, "حدد العامل المطلوب إيصاله");
        var line = await db.Set<PayrollLine>().AsNoTracking().Include(x => x.Worker).Include(x => x.Payroll).SingleOrDefaultAsync(x => x.PayrollId == payrollId && x.Id == o.LineId)
            ?? throw new BusinessException("بند الأجر غير موجود");
        var p = line.Payroll;
        var doc = new PrintableDocument
        {
            Type = PrintTypes.PayrollSlip, SourceId = payrollId, Title = "إيصال استلام راتب", Number = p.Number + "-" + line.WorkerId, Date = p.PaidDate ?? p.End,
            Amount = line.Net, AmountInWords = ArabicNumberToWords.Egp(Math.Max(0, line.Net)), Signatures = ["توقيع العامل", "المحاسب", "المدير"]
        };
        doc.Info.Add(new("العامل", line.Worker.Name));
        doc.Info.Add(new("الفترة", Day(p.Start) + " إلى " + Day(p.End)));
        doc.Info.Add(new("أيام الحضور / الغياب", line.PresentDays + " / " + line.AbsentDays));
        var t = new PrintTable { Title = "تفاصيل الراتب", Headers = ["البند", "القيمة (ج.م)"], Widths = [4f, 2f] };
        t.Rows.Add(["الأجر الأساسي", Money(line.BaseWage)]);
        t.Rows.Add(["الإضافي", Money(line.Overtime)]);
        t.Rows.Add(["خصم الغياب", Money(-line.AbsenceDeduction)]);
        t.Rows.Add(["خصم السلف", Money(-line.AdvanceDeduction)]);
        if (line.Adjustment != 0) t.Rows.Add(["تسوية" + (string.IsNullOrWhiteSpace(line.AdjustmentReason) ? "" : " — " + line.AdjustmentReason), Money(line.Adjustment)]);
        doc.Tables.Add(t);
        doc.Totals.Add(new("الصافي المستلم", Money(line.Net)));
        return doc;
    }

    // ---------- عرض سعر / أمر بيع / أمر شراء ----------
    private async Task<PrintableDocument> Order(int id, OrderKind kind)
    {
        var o = await db.Set<OrderHeader>().AsNoTracking().AsSplitQuery().Include(x => x.Party).Include(x => x.PaymentTerm).Include(x => x.Lines).ThenInclude(x => x.Item)
            .SingleOrDefaultAsync(x => x.Id == id && EF.Property<OrderKind>(x, "Kind") == kind) ?? throw new BusinessException("المستند غير موجود");
        var (type, title, label) = kind switch { OrderKind.Quotation => (PrintTypes.Quotation, "عرض سعر", "العميل"), OrderKind.SalesOrder => (PrintTypes.SalesOrder, "أمر بيع", "العميل"), _ => (PrintTypes.PurchaseOrder, "أمر شراء", "المورد") };
        var doc = new PrintableDocument
        {
            Type = type, SourceId = id, Title = title, Number = o.Number, Date = o.Date, Notes = o.Notes, Info = PartyInfo(label, o.Party), ShowTerms = true,
            Cancelled = o.Status is OrderStatus.Cancelled or OrderStatus.Rejected, CancelReason = o.CloseReason, Signatures = ["الطرف", "المحاسب", "المدير"]
        };
        doc.Info.Add(new("الحالة", Labels.Order(o.Status)));
        if (o.ValidUntil.HasValue) doc.Info.Add(new("صالح حتى", Day(o.ValidUntil.Value)));
        if (o.ExpectedDate.HasValue) doc.Info.Add(new("التاريخ المتوقع", Day(o.ExpectedDate.Value)));
        if (o.PaymentTerm != null) doc.Info.Add(new("شروط السداد", o.PaymentTerm.Name));
        var t = new PrintTable { Title = "البنود", Headers = ["م", "الصنف", "الكمية (كجم)", "السعر / كجم", "الخصم", "الصافي"], Widths = [0.6f, 3.4f, 1.6f, 1.5f, 1.3f, 1.7f] };
        var n = 0;
        foreach (var l in o.Lines.OrderBy(x => x.Id)) t.Rows.Add([(++n).ToString(), l.Item.Name, Kg(l.OrderedKg), Money(l.UnitPrice), Money(l.DiscountAmount + l.DocumentDiscountShare), Money(l.Total)]);
        doc.Tables.Add(t);
        doc.Totals.Add(new("الإجمالي قبل الخصم", Money(o.GrossTotal)));
        if (o.GrossTotal != o.Total) doc.Totals.Add(new("إجمالي الخصم", Money(o.GrossTotal - o.Total)));
        doc.Totals.Add(new("الصافي", Money(o.Total)));
        doc.Amount = o.Total;
        doc.AmountInWords = ArabicNumberToWords.Egp(o.Total);
        return doc;
    }
}
