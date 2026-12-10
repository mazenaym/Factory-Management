using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-054: server-side discount calculation, price-list quotes, payment terms and the customer credit rule.
public class CommercialService(ApplicationDbContext db, IHttpContextAccessor accessor, AgingService agingReport)
{
    public sealed record LineInput(decimal Quantity, decimal UnitPrice, decimal? DiscountPercent, decimal DiscountAmount);
    public sealed record PricedLine(decimal Gross, decimal? DiscountPercent, decimal Discount, decimal Share, decimal Net);
    public sealed record Priced(IReadOnlyList<PricedLine> Lines, decimal Gross, decimal LineDiscount, decimal DocumentDiscount, decimal Net)
    {
        public decimal DiscountTotal => LineDiscount + DocumentDiscount;
    }
    public sealed record Quote(int PriceListItemId, int PriceListId, string ListName, decimal PricePerKg, decimal MinQuantityKg);

    // Money: 2 places, away from zero (Rules.Money). The header discount is spread in whole piastres by the largest-remainder
    // method over the line values after their own discount, so the shares always sum exactly to the header discount and
    // no line goes negative. Ties go to the earlier line.
    public static Priced Calculate(IReadOnlyList<LineInput> lines, decimal documentDiscount, decimal maxLinePercent, decimal maxDocumentPercent)
    {
        Rules.Require(lines.Count > 0, "أدخل بنود الفاتورة");
        var priced = new List<(decimal Gross, decimal? Percent, decimal Discount)>();
        foreach (var l in lines)
        {
            var gross = Rules.Money(l.Quantity * l.UnitPrice);
            decimal discount;
            decimal? percent = null;
            if (l.DiscountPercent is > 0)
            {
                Rules.Require(l.DiscountAmount == 0, "خصم البند يكون نسبة أو مبلغاً، وليس الاثنين معاً");
                Rules.Require(l.DiscountPercent <= 100 && decimal.Round(l.DiscountPercent.Value, 2) == l.DiscountPercent, "نسبة خصم البند بين 0 و100 بحد أقصى منزلتين");
                percent = l.DiscountPercent;
                discount = Rules.Money(gross * percent.Value / 100);
            }
            else
            {
                Rules.Require(l.DiscountPercent is null or 0, "نسبة خصم البند لا تكون سالبة");
                Rules.Amount(l.DiscountAmount);
                Rules.Require(l.DiscountAmount <= gross, "خصم البند أكبر من قيمته");
                discount = l.DiscountAmount;
            }
            Rules.Require(discount == 0 || discount * 100 <= gross * maxLinePercent,
                $"خصم البند يتجاوز الحد الأقصى المسموح ({maxLinePercent:0.##}%). راجع الخصم أو اطلب تعديل الحد من الإعدادات.");
            priced.Add((gross, percent, discount));
        }
        Rules.Amount(documentDiscount);
        var afters = priced.Select(x => x.Gross - x.Discount).ToArray();
        var available = afters.Sum();
        Rules.Require(documentDiscount <= available, "خصم الفاتورة أكبر من صافي البنود");
        var shares = new decimal[afters.Length];
        if (documentDiscount > 0)
        {
            var exact = afters.Select(x => documentDiscount * x / available).ToArray();
            for (var i = 0; i < shares.Length; i++) shares[i] = Math.Min(afters[i], decimal.Round(exact[i], 2, MidpointRounding.ToZero));
            var left = documentDiscount - shares.Sum();
            var order = Enumerable.Range(0, shares.Length).OrderByDescending(i => exact[i] - shares[i]).ThenBy(i => i).ToList();
            while (left > 0)
            {
                var moved = false;
                foreach (var i in order)
                {
                    if (left == 0) break;
                    if (shares[i] + 0.01m > afters[i]) continue;
                    shares[i] += 0.01m; left -= 0.01m; moved = true;
                }
                Rules.Require(moved, "تعذر توزيع خصم الفاتورة على البنود");
            }
        }
        var grossTotal = priced.Sum(x => x.Gross);
        var lineDiscount = priced.Sum(x => x.Discount);
        Rules.Require(grossTotal == 0 ? lineDiscount + documentDiscount == 0 : (lineDiscount + documentDiscount) * 100 <= grossTotal * maxDocumentPercent,
            $"إجمالي خصم الفاتورة يتجاوز الحد الأقصى المسموح ({maxDocumentPercent:0.##}%).");
        var result = priced.Select((x, i) => new PricedLine(x.Gross, x.Percent, x.Discount, shares[i], x.Gross - x.Discount - shares[i])).ToList();
        return new Priced(result, grossTotal, lineDiscount, documentDiscount, result.Sum(x => x.Net));
    }

    public async Task<CommercialSettings> Settings() =>
        await db.Set<CommercialSettings>().OrderBy(x => x.Id).FirstOrDefaultAsync() ?? new CommercialSettings();

    // Party list first (active, right kind, valid on the date, with a matching tier), then the default list of the kind.
    public async Task<Quote?> PriceFor(PriceListKind kind, int? partyId, int itemId, decimal quantity, DateOnly date)
    {
        var partyList = partyId == null ? null : await db.Set<PartyCommercialTerms>().Where(x => x.PartyId == partyId).Select(x => x.PriceListId).SingleOrDefaultAsync();
        var lists = db.Set<PriceList>().Where(x => x.Kind == kind && x.IsActive && (x.ValidFrom == null || x.ValidFrom <= date) && (x.ValidTo == null || x.ValidTo >= date));
        foreach (var listId in new[] { partyList, await lists.Where(x => x.IsDefault).Select(x => (int?)x.Id).SingleOrDefaultAsync() })
        {
            if (listId == null || !await lists.AnyAsync(x => x.Id == listId)) continue;
            var tier = await db.Set<PriceListItem>().Where(x => x.PriceListId == listId && x.ItemId == itemId && x.IsActive && x.MinQuantityKg <= quantity)
                .OrderByDescending(x => x.MinQuantityKg).Select(x => new Quote(x.Id, x.PriceListId, x.PriceList.Name, x.PricePerKg, x.MinQuantityKg)).FirstOrDefaultAsync();
            if (tier != null) return tier;
        }
        return null;
    }

    // Explicit term, else the party's default term, else the cash term (DaysNet 0).
    public async Task<PaymentTerm> TermFor(int? termId, int partyId)
    {
        termId ??= await db.Set<PartyCommercialTerms>().Where(x => x.PartyId == partyId).Select(x => x.DefaultPaymentTermId).SingleOrDefaultAsync();
        var term = termId == null
            ? await db.Set<PaymentTerm>().Where(x => x.IsActive && x.DaysNet == 0).OrderBy(x => x.Id).FirstOrDefaultAsync()
            : await db.Set<PaymentTerm>().SingleOrDefaultAsync(x => x.Id == termId && x.IsActive);
        Rules.Require(term != null, "اختر شرط سداد نشطاً");
        return term!;
    }

    public sealed record CreditStatus(decimal? Limit, decimal Used, decimal? Available, decimal Overdue, int? MaxOverdueDays, int OldestOverdueDays);

    public async Task<CreditStatus> Credit(int customerId, DateOnly asOf)
    {
        var terms = await db.Set<PartyCommercialTerms>().AsNoTracking().SingleOrDefaultAsync(x => x.PartyId == customerId);
        var used = await db.Set<LedgerEntry>().Where(x => x.PartyId == customerId).SumAsync(x => x.Amount);
        var aging = (await agingReport.Report(PartyKind.Customer, asOf, customerId)).SingleOrDefault();
        var overdue = aging?.Documents.Where(x => x.DaysOverdue > 0 && x.Open > 0).ToList() ?? [];
        return new CreditStatus(terms?.CreditLimit, used, terms?.CreditLimit - used, overdue.Sum(x => x.Open), terms?.MaxOverdueDays, overdue.Count == 0 ? 0 : overdue.Max(x => x.DaysOverdue));
    }

    // Runs inside the sale's serialized transaction, before the sale's own ledger entry is added.
    // Returns the Arabic reason the sale is blocked, or null when it is within limits.
    public async Task<string?> CreditViolation(int customerId, decimal unpaidPart, DateOnly date)
    {
        var status = await Credit(customerId, date);
        var reasons = new List<string>();
        if (status.Limit.HasValue && status.Used + unpaidPart > status.Limit)
            reasons.Add($"الرصيد الحالي {status.Used:N2} + غير المحصل من الفاتورة {unpaidPart:N2} يتجاوز حد الائتمان {status.Limit:N2} ج.م");
        if (status.MaxOverdueDays.HasValue && status.OldestOverdueDays > status.MaxOverdueDays)
            reasons.Add($"لدى العميل فواتير متأخرة {status.OldestOverdueDays} يوماً (الحد {status.MaxOverdueDays} يوماً) بقيمة {status.Overdue:N2} ج.م");
        return reasons.Count == 0 ? null : string.Join("؛ ", reasons);
    }

    public string? CurrentUser() => accessor.HttpContext?.User.Identity?.Name;

    // Overrides are an Admin/Owner decision. Internal callers without an HTTP request (tests, seeding) act as the system owner.
    public bool CanOverride()
    {
        var user = accessor.HttpContext?.User;
        return user == null || user.IsInRole("Admin") || user.IsInRole("Owner");
    }

    // Shared by sales and purchases: validates, prices and stores the commercial evidence of a new document.
    public async Task<Priced> Apply(MaterialDocument d, PriceListKind kind, IReadOnlyList<(MaterialDocumentLine Line, decimal? Percent, decimal Amount)> lines,
        decimal documentDiscount, int? paymentTermId)
    {
        var settings = await Settings();
        var priced = Calculate(lines.Select(x => new LineInput(x.Line.Quantity, x.Line.UnitPrice, x.Percent, x.Amount)).ToList(), documentDiscount,
            settings.MaxLineDiscountPercent, settings.MaxDocumentDiscountPercent);
        var term = await TermFor(paymentTermId, d.PartyId!.Value);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i].Line;
            var p = priced.Lines[i];
            line.Total = p.Net;
            var quote = await PriceFor(kind, d.PartyId, line.ItemId, line.Quantity, d.Date);
            var fromList = quote != null && quote.PricePerKg == line.UnitPrice;
            db.Add(new DocumentLineCommercial
            {
                DocumentLine = line, GrossTotal = p.Gross, DiscountPercent = p.DiscountPercent, DiscountAmount = p.Discount, DocumentDiscountShare = p.Share,
                PriceSource = fromList ? PriceSource.List : PriceSource.Manual, PriceListItemId = fromList ? quote!.PriceListItemId : null, ListUnitPrice = quote?.PricePerKg
            });
        }
        db.Add(new DocumentCommercialTerms
        {
            Document = d, PaymentTermId = term.Id, DaysNet = term.DaysNet, DueDate = d.Date.AddDays(term.DaysNet),
            GrossTotal = priced.Gross, LineDiscountTotal = priced.LineDiscount, DocumentDiscountAmount = priced.DocumentDiscount, DiscountTotal = priced.DiscountTotal
        });
        return priced;
    }
}
