using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

/// <summary>Read-only reports over saved costs. No valuation or expense policy is inferred.</summary>
public class ProfitabilityReportService(ApplicationDbContext db)
{
    public static readonly Dictionary<string, string> Sections = new()
    {
        ["Material"] = "ربحية الأصناف", ["Source"] = "ربحية الدفعات", ["Monthly"] = "ربحية الشغل",
        ["Prices"] = "فرق الأسعار", ["Valuation"] = "قيمة المخزون", ["Expenses"] = "مصاريف المصنع"
    };
    static string N(decimal value) => value.ToDisplayNumber();
    static string Ratio(decimal numerator, decimal denominator) => denominator == 0 ? "—" : N(numerator / denominator);
    static string Margin(decimal revenue, decimal cost) => revenue == 0 ? "—" : ((revenue - cost) / revenue * 100).ToDisplayNumber();
    static string InventoryGroup(MaterialStage stage) => stage switch
    {
        MaterialStage.Mixed or MaterialStage.SortedRaw => "خامات", MaterialStage.Crushed => "تحت التشغيل",
        MaterialStage.Granulated => "منتج تام", MaterialStage.SellableWaste => "هالك قابل للبيع", _ => "أخرى — غير مصنف"
    };
    sealed record Portion(int SourceId, int ItemId, DateOnly Date, int CustomerId, decimal Kg, decimal Revenue, decimal Cost, bool Return = false, decimal DamagedCost = 0);
    sealed record StockPortion(int SourceId, int BatchId, int ItemId, decimal Kg, decimal Cost, DateOnly Date);

    public async Task<ProfitabilityReportViewModel> Get(ProfitabilityFilter f)
    {
        Rules.Require(Sections.ContainsKey(f.Section), "قسم تقرير غير موجود");
        f.From ??= f.Section == "Valuation" ? DateOnly.MinValue : new DateOnly(BusinessClock.Today.Year, BusinessClock.Today.Month, 1);
        f.To ??= f.Section == "Valuation" ? DateOnly.MaxValue : BusinessClock.Today;
        Rules.Require(f.From <= f.To, "تاريخ البداية يجب ألا يتجاوز تاريخ النهاية");
        Rules.Require(f.Stage == null || Enum.IsDefined(f.Stage.Value), "مرحلة غير صحيحة");
        Rules.Require(f.Page > 0 && f.Page <= 100000, "رقم الصفحة غير صحيح");
        if (f.Section == "Valuation") Rules.Require(f.CustomerId == null, "مرشح العميل لا ينطبق على مخزون غير مباع");
        if (f.Section == "Expenses") Rules.Require(f.ItemId == null && f.Stage == null && f.SupplierId == null && f.CustomerId == null && f.BatchId == null,
            "لم يُعتمد توزيع مصروفات المصنع على المرشحات؛ اختر الفترة فقط لعرض سجل المصنع دون نسبة مصاريف إلى صنف أو طرف");

        // A consistent database read prevents a concurrent posting changing totals between queries.
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var items = await db.Items.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();
        var parties = await db.Parties.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync();
        var batches = await db.Batches.AsNoTracking().Include(x => x.DocumentLine).ThenInclude(x => x.Document).ToListAsync();
        var batchMap = batches.ToDictionary(x => x.Id);
        var roots = batches.Where(x => x.DocumentLine.Document.Kind is DocumentKind.Purchase or DocumentKind.OpeningBalance).OrderBy(x => x.Id).ToList();
        Rules.Require(f.ItemId == null || items.Any(x => x.Id == f.ItemId), "المادة غير موجودة");
        Rules.Require(f.SupplierId == null || parties.Any(x => x.Id == f.SupplierId && x.Kind == PartyKind.Supplier), "المورد غير موجود");
        Rules.Require(f.CustomerId == null || parties.Any(x => x.Id == f.CustomerId && x.Kind == PartyKind.Customer), "العميل غير موجود");
        Rules.Require(f.BatchId == null || roots.Any(x => x.Id == f.BatchId), "اختر دفعة شراء أو رصيد افتتاحي");
        var itemMap = items.ToDictionary(x => x.Id);
        var r = new ProfitabilityReportViewModel { Filter = f, Title = Sections[f.Section], Items = items,
            Suppliers = parties.Where(x => x.Kind == PartyKind.Supplier).ToList(), Customers = parties.Where(x => x.Kind == PartyKind.Customer).ToList(), SourceBatches = roots };
        r.Notices.Add("المبيعات بتاريخ المستند المعتمد؛ الملغى مستبعد حسب حالته الحالية حتى لو أُلغي لاحقاً. لا يمثل هذا إقفالاً تاريخياً أو إعادة بناء أرصدة مخزون نهاية شهر سابق.");
        r.Notices.Add("مرتجعات المبيعات المعتمدة تُطرح بتاريخ المرتجع: إيرادها بالسعر الصافي الأصلي وتكلفتها بتكلفة البيع المحفوظة (السليم والتالف؛ التالف يظهر خسارة منفصلة). الإيراد والتكلفة والكميات صافية بعد المرتجعات.");
        r.Notices.Add("الإجماليات لكل النتائج المطابقة، وليست الصفحة فقط. التكلفة تاريخية محفوظة وليست مشتريات الشهر أو سعر السوق.");
        var origins = (await db.Set<BatchOrigin>().AsNoTracking().OrderBy(x => x.SourceBatchId).ToListAsync()).ToLookup(x => x.BatchId);
        var rootIds = roots.Select(x => x.Id).ToHashSet();
        List<BatchOrigin> Evidence(int batchId)
        {
            var evidence = origins[batchId].ToList();
            Rules.Require(evidence.Count > 0 && evidence.All(x => x.Quantity >= 0 && rootIds.Contains(x.SourceBatchId)),
                "أدلة أصول المخزون مفقودة أو غير صحيحة للدفعة " + batchMap[batchId].Number + "; راجع سجل الدفعة قبل نسب الربح أو المخزون إلى المصادر");
            Rules.Require(evidence.Sum(x => x.Quantity) == batchMap[batchId].OriginalKg,
                "كميات أصول الدفعة لا تتفق مع الكمية الأصلية؛ لا يمكن إصدار نسبة مصدر موثوقة");
            return evidence;
        }
        bool ItemMatches(int id) => (!f.ItemId.HasValue || id == f.ItemId) && (!f.Stage.HasValue || itemMap[id].Stage == f.Stage);
        var selectedRoots = roots.Where(x => x.DocumentLine.Document.Status == DocumentStatus.Finalized && (!f.BatchId.HasValue || x.Id == f.BatchId)
            && (!f.SupplierId.HasValue || x.DocumentLine.Document.Kind == DocumentKind.Purchase && x.DocumentLine.Document.PartyId == f.SupplierId)).Select(x => x.Id).ToHashSet();
        var sales = await db.Set<MaterialDocumentLine>().AsNoTracking().Include(x => x.Document).Include(x => x.Allocations)
            .Where(x => x.Document.Kind == DocumentKind.Sale && x.Document.Status == DocumentStatus.Finalized && x.Document.Date <= f.To).ToListAsync();
        var needsAncestry = f.Section == "Source" || f.SupplierId.HasValue || f.BatchId.HasValue;
        var portions = new List<Portion>();
        foreach (var sale in sales.Where(x => ItemMatches(x.ItemId) && (!f.CustomerId.HasValue || x.Document.PartyId == f.CustomerId)))
        {
            var allocations = sale.Allocations.OrderBy(x => x.Id).ToList();
            Rules.Require(allocations.Count > 0 && allocations.Sum(x => x.Quantity) == sale.Quantity, "تخصيصات البيع غير مكتملة؛ لا يمكن حساب ربحية موثوقة");
            if (!needsAncestry)
            {
                portions.Add(new(0, sale.ItemId, sale.Document.Date, sale.Document.PartyId!.Value, sale.Quantity, sale.Total, allocations.Sum(x => x.Cost)));
                continue;
            }
            var revenues = Rules.Allocate(sale.Total, allocations.Select(x => x.Quantity).ToArray());
            for (var a = 0; a < allocations.Count; a++)
            {
                var allocation = allocations[a];
                var evidence = Evidence(allocation.BatchId);
                var weights = evidence.Select(x => x.Quantity).ToArray();
                var kg = Rules.Allocate(allocation.Quantity, weights);
                var revenue = Rules.Allocate(revenues[a], weights);
                var cost = Rules.Allocate(allocation.Cost, weights);
                for (var s = 0; s < evidence.Count; s++)
                    if (selectedRoots.Contains(evidence[s].SourceBatchId)) portions.Add(new(evidence[s].SourceBatchId, sale.ItemId, sale.Document.Date,
                        sale.Document.PartyId!.Value, kg[s], revenue[s], cost[s]));
            }
        }
        // TASK-055: finalized sales returns are negative portions on the RETURN date: revenue at the credited NET value and
        // cost at the saved allocation cost (good and damaged goods both leave COGS; the damaged cost is shown as a loss).
        var returnLines = await db.Set<DocumentReturnLine>().AsNoTracking().Include(x => x.DocumentLine).ThenInclude(x => x.Document).Include(x => x.Allocations)
            .Where(x => x.DocumentLine.Document.Kind == DocumentKind.SaleReturn && x.DocumentLine.Document.Status == DocumentStatus.Finalized && x.DocumentLine.Document.Date <= f.To).ToListAsync();
        foreach (var ret in returnLines.Where(x => ItemMatches(x.DocumentLine.ItemId) && (!f.CustomerId.HasValue || x.DocumentLine.Document.PartyId == f.CustomerId)))
        {
            var line = ret.DocumentLine;
            var damaged = ret.Condition == ReturnCondition.Damaged;
            var allocations = ret.Allocations.OrderBy(x => x.Id).ToList();
            Rules.Require(allocations.Count > 0 && allocations.Sum(x => x.Quantity) == line.Quantity, "تخصيصات المرتجع غير مكتملة؛ لا يمكن حساب ربحية موثوقة");
            if (!needsAncestry)
            {
                portions.Add(new(0, line.ItemId, line.Document.Date, line.Document.PartyId!.Value, -line.Quantity, -line.Total, -ret.Cost, true, damaged ? ret.Cost : 0));
                continue;
            }
            var revenues = Rules.Allocate(line.Total, allocations.Select(x => x.Quantity).ToArray());
            for (var a = 0; a < allocations.Count; a++)
            {
                var allocation = allocations[a];
                var evidence = Evidence(allocation.BatchId);
                var weights = evidence.Select(x => x.Quantity).ToArray();
                var kg = Rules.Allocate(allocation.Quantity, weights);
                var revenue = Rules.Allocate(revenues[a], weights);
                var cost = Rules.Allocate(allocation.Cost, weights);
                for (var s = 0; s < evidence.Count; s++)
                    if (selectedRoots.Contains(evidence[s].SourceBatchId)) portions.Add(new(evidence[s].SourceBatchId, line.ItemId, line.Document.Date,
                        line.Document.PartyId!.Value, -kg[s], -revenue[s], -cost[s], true, damaged ? cost[s] : 0));
            }
        }
        var stock = new List<StockPortion>();
        foreach (var batch in batches.Where(x => x.AvailableKg > 0 && ItemMatches(x.ItemId)))
        {
            if (!needsAncestry)
            {
                stock.Add(new(0, batch.Id, batch.ItemId, batch.AvailableKg, batch.RemainingCost, batch.Date));
                continue;
            }
            var evidence = Evidence(batch.Id);
            var weights = evidence.Select(x => x.Quantity).ToArray();
            var kg = Rules.Allocate(batch.AvailableKg, weights);
            var cost = Rules.Allocate(batch.RemainingCost, weights);
            for (var s = 0; s < evidence.Count; s++)
                if (selectedRoots.Contains(evidence[s].SourceBatchId)) stock.Add(new(evidence[s].SourceBatchId, batch.Id, batch.ItemId, kg[s], cost[s], batch.Date));
        }
        var current = portions.Where(x => x.Date >= f.From).ToList();
        // TASK-054: revenue is NET of discounts (line totals are net). Gross and discount are shown beside it when the
        // report is not split by source batch (discounts are not attributed to sources).
        decimal? saleDiscount = null;
        if (!needsAncestry)
            saleDiscount = (await db.Set<DocumentLineCommercial>().AsNoTracking()
                .Where(x => x.DocumentLine.Document.Kind == DocumentKind.Sale && x.DocumentLine.Document.Status == DocumentStatus.Finalized && x.DocumentLine.Document.Date >= f.From && x.DocumentLine.Document.Date <= f.To
                    && (!f.CustomerId.HasValue || x.DocumentLine.Document.PartyId == f.CustomerId))
                .Select(x => new { x.DocumentLine.ItemId, Discount = x.DiscountAmount + x.DocumentDiscountShare }).ToListAsync())
                .Where(x => ItemMatches(x.ItemId)).Sum(x => x.Discount);
        var rows = new List<string[]>();
        void SaleTotals()
        {
            var kg = current.Sum(x => x.Kg); var revenue = current.Sum(x => x.Revenue); var cost = current.Sum(x => x.Cost);
            var returned = current.Where(x => x.Return).ToList();
            if (returned.Count > 0)
                r.Totals.AddRange([new("إيراد المبيعات قبل المرتجعات", revenue - returned.Sum(x => x.Revenue)), new("مرتجعات المبيعات", -returned.Sum(x => x.Revenue)),
                    new("تكلفة المرتجعات المخصومة من COGS", -returned.Sum(x => x.Cost)), new("منها تكلفة مرتجعات تالفة (خسارة)", returned.Sum(x => x.DamagedCost))]);
            if (saleDiscount.HasValue) r.Totals.AddRange([new("إيراد قبل الخصم", revenue + saleDiscount.Value), new("خصم مبيعات", saleDiscount.Value)]);
            r.Totals.AddRange([new("بيع كجم", kg, "N6"), new("إيراد البيع", revenue), new("تكلفة البضاعة المباعة", cost), new("مجمل الربح", revenue - cost),
                new("متوسط بيع / كجم", kg == 0 ? null : revenue / kg), new("متوسط تكلفة مباعة / كجم", kg == 0 ? null : cost / kg),
                new("هامش مجمل الربح %", revenue == 0 ? null : (revenue - cost) / revenue * 100, "N2")]);
        }
        if (f.SupplierId.HasValue || f.BatchId.HasValue || f.Section == "Source")
            r.Notices.Add("نسبة إيراد وتكلفة ومخزون الدفعات المختلطة للمصادر تقدير محاسبي بأوزان الأصول المحفوظة، وليست إثباتاً مادياً للأصل أو تكلفة مصدر مقاسة. يوزع فرق التقريب على آخر مصدر بترتيب رقمه الداخلي.");
        switch (f.Section)
        {
            case "Material":
                r.Columns = ["الصنف / الرقم", "المرحلة", "بيع كجم", "إيراد البيع", "متوسط بيع / كجم", "تكلفة البضاعة المباعة", "متوسط تكلفة / كجم", "مجمل الربح", "هامش %"];
                foreach (var g in current.GroupBy(x => x.ItemId).OrderBy(x => itemMap[x.Key].Name).ThenBy(x => x.Key))
                {
                    var kg = g.Sum(x => x.Kg); var revenue = g.Sum(x => x.Revenue); var cost = g.Sum(x => x.Cost);
                    rows.Add([itemMap[g.Key].Name + " / " + g.Key, Labels.Name(itemMap[g.Key].Stage), N(kg), N(revenue), Ratio(revenue, kg), N(cost), Ratio(cost, kg), N(revenue - cost), Margin(revenue, cost)]);
                }
                SaleTotals();
                break;
            case "Source":
                r.Columns = ["دفعة المصدر", "نوع المصدر / المادة", "المورد", "أصل كجم", "تكلفة الشراء / الافتتاح الأصلية", "مستهلك من المصدر كجم (حالي)", "متبقي حالي مع النواتج كجم", "بيع من النواتج بالفترة كجم", "إيراد منسوب", "تكلفة مباعة منسوبة", "مجمل ربح محقق بالفترة", "قيمة مخزون حالي منسوبة", "الحالة"];
                var rootMovements = await db.Set<InventoryTransaction>().AsNoTracking().Where(x => rootIds.Contains(x.BatchId))
                    .Select(x => new { x.BatchId, x.Quantity, x.IsReversal }).ToListAsync();
                // Receipt reversals are not consumption. Net consumption reverses only positive reversal movements.
                var consumed = rootMovements.GroupBy(x => x.BatchId).ToDictionary(g => g.Key,
                    g => g.Sum(x => !x.IsReversal && x.Quantity < 0 ? -x.Quantity : x.IsReversal && x.Quantity > 0 ? -x.Quantity : 0));
                var visibleRoots = roots.Where(x => selectedRoots.Contains(x.Id)
                    && (!f.ItemId.HasValue && !f.Stage.HasValue && !f.CustomerId.HasValue || current.Any(p => p.SourceId == x.Id) || !f.CustomerId.HasValue && stock.Any(p => p.SourceId == x.Id))).ToList();
                foreach (var root in visibleRoots)
                {
                    var sold = current.Where(x => x.SourceId == root.Id).ToList(); var remaining = stock.Where(x => x.SourceId == root.Id).ToList();
                    var rev = sold.Sum(x => x.Revenue); var cogs = sold.Sum(x => x.Cost); var kg = remaining.Sum(x => x.Kg);
                    rows.Add([root.Number, Labels.Name(root.DocumentLine.Document.Kind) + " / " + itemMap[root.ItemId].Name,
                        parties.SingleOrDefault(x => x.Id == root.DocumentLine.Document.PartyId)?.Name ?? "غير معروف / افتتاح", N(root.OriginalKg), N(root.OriginalCost), N(consumed.GetValueOrDefault(root.Id)), N(kg), N(sold.Sum(x => x.Kg)),
                        N(rev), N(cogs), N(rev - cogs), N(remaining.Sum(x => x.Cost)), kg > 0 ? "متبقي مخزون — نتيجة جزئية" : "لا مخزون مطابق حالياً — ليس إقفالاً نهائياً"]);
                }
                SaleTotals();
                var visibleIds = visibleRoots.Select(x => x.Id).ToHashSet();
                r.Totals.AddRange([new("أصل كجم للمصادر الظاهرة", visibleRoots.Sum(x => x.OriginalKg)), new("تكلفة المصادر الأصلية", visibleRoots.Sum(x => x.OriginalCost)),
                    new("مستهلك من المصادر كجم (حالي)", visibleRoots.Sum(x => consumed.GetValueOrDefault(x.Id))), new("المتبقي الحالي مع النواتج كجم", stock.Where(x => visibleIds.Contains(x.SourceId)).Sum(x => x.Kg)),
                    new("قيمة المخزون الحالية المنسوبة", stock.Where(x => visibleIds.Contains(x.SourceId)).Sum(x => x.Cost))]);
                r.Notices.Add("الفترة والعميل يرشحان المبيعات المحققة فقط. أصل الدفعة واستهلاكها الإجمالي أرصدة عمر الدفعة؛ المخزون حالي، لا يُنسب لعميل مستقبلي. مرشح الصنف/المرحلة يحدد النواتج المباعة والمتبقية؛ أصل المصدر الكامل ليس وزناً مساوياً للناتج بعد الفاقد.");
                break;
            case "Valuation":
                r.Columns = ["مجموعة المخزون", "المرحلة", "الصنف / الرقم", "كجم حالي", "قيمة حالية تاريخية"];
                // Dates select receipt cohorts, not a fictitious historical closing balance.
                var inventory = stock.Where(x => x.Date >= f.From && x.Date <= f.To).ToList();
                foreach (var g in inventory.GroupBy(x => x.ItemId).OrderBy(x => itemMap[x.Key].Stage).ThenBy(x => x.Key))
                {
                    var stage = itemMap[g.Key].Stage;
                    var group = InventoryGroup(stage);
                    rows.Add([group, Labels.Name(stage), itemMap[g.Key].Name + " / " + g.Key, N(g.Sum(x => x.Kg)), N(g.Sum(x => x.Cost))]);
                }
                r.Totals.AddRange([new("رصيد حالي كجم للدفعات المستلمة بالفترة", inventory.Sum(x => x.Kg)), new("قيمة حالية للدفعات المستلمة بالفترة", inventory.Sum(x => x.Cost))]);
                foreach (var group in new[] { "خامات", "تحت التشغيل", "منتج تام", "هالك قابل للبيع", "أخرى — غير مصنف" })
                {
                    var balances = inventory.Where(x => InventoryGroup(itemMap[x.ItemId].Stage) == group).ToList();
                    r.Totals.Add(new(group + " — كجم", balances.Sum(x => x.Kg)));
                    r.Totals.Add(new(group + " — قيمة", balances.Sum(x => x.Cost)));
                }
                r.Notices.Add("هذا رصيد حالي للدفعات المستلمة خلال الفترة المختارة، وليس قيمة المخزون كما كانت في تاريخ النهاية. اختر فترة تشمل كل الاستلامات لعرض كامل الرصيد الحالي. لا يطبّق مرشح العميل على مخزون غير مباع.");
                break;
            case "Prices":
                await Prices();
                break;
            case "Monthly":
            case "Expenses":
                await ExpensesAndMonths();
                break;
        }
        r.RowCount = rows.Count;
        r.Rows = rows.Skip((f.Page - 1) * f.PageSize).Take(f.PageSize).ToList();
        await transaction.CommitAsync();
        return r;

        async Task Prices()
        {
            r.Columns = ["الصنف / الرقم", "المرحلة", "الشهر", "شراء كجم", "متوسط شراء مرجح", "بيع كجم", "متوسط بيع مرجح", "متوسط تكلفة مباعة / كجم", "مجمل الربح / كجم", "تغير شراء عن الشهر السابق %", "تغير بيع %", "تغير تكلفة %"];
            var purchases = await db.Set<MaterialDocumentLine>().AsNoTracking().Include(x => x.Document).Where(x => x.Document.Kind == DocumentKind.Purchase && x.Document.Status == DocumentStatus.Finalized && x.Document.Date <= f.To).ToListAsync();
            var buys = purchases.Where(x => ItemMatches(x.ItemId) && (!f.SupplierId.HasValue || x.Document.PartyId == f.SupplierId)
                && (!f.BatchId.HasValue || roots.Any(b => b.Id == f.BatchId && b.DocumentLineId == x.Id))).ToList();
            var ids = buys.Select(x => x.ItemId).Concat(portions.Select(x => x.ItemId)).Distinct().OrderBy(x => itemMap[x].Name).ThenBy(x => x);
            DateOnly Month(DateOnly d) => new(d.Year, d.Month, 1);
            foreach (var id in ids)
            {
                var months = buys.Where(x => x.ItemId == id && x.Document.Date >= f.From).Select(x => Month(x.Document.Date))
                    .Concat(current.Where(x => x.ItemId == id).Select(x => Month(x.Date))).Distinct().OrderBy(x => x);
                foreach (var month in months)
                {
                    var b = buys.Where(x => x.ItemId == id && Month(x.Document.Date) == month && x.Document.Date >= f.From).ToList();
                    var s = current.Where(x => x.ItemId == id && Month(x.Date) == month).ToList();
                    var prev = month == DateOnly.MinValue ? (DateOnly?)null : month.AddMonths(-1);
                    var pb = buys.Where(x => x.ItemId == id && Month(x.Document.Date) == prev).ToList();
                    var ps = portions.Where(x => x.ItemId == id && Month(x.Date) == prev).ToList();
                    var bq = b.Sum(x => x.Quantity); var sq = s.Sum(x => x.Kg);
                    decimal? avgBuy = bq == 0 ? null : b.Sum(x => x.Quantity * x.UnitPrice) / bq;
                    decimal? avgSell = sq == 0 ? null : s.Sum(x => x.Revenue) / sq;
                    decimal? avgCost = sq == 0 ? null : s.Sum(x => x.Cost) / sq;
                    decimal? pBuy = pb.Sum(x => x.Quantity) == 0 ? null : pb.Sum(x => x.Quantity * x.UnitPrice) / pb.Sum(x => x.Quantity);
                    decimal? pSell = ps.Sum(x => x.Kg) == 0 ? null : ps.Sum(x => x.Revenue) / ps.Sum(x => x.Kg);
                    decimal? pCost = ps.Sum(x => x.Kg) == 0 ? null : ps.Sum(x => x.Cost) / ps.Sum(x => x.Kg);
                    string Change(decimal? a, decimal? previous) => a.HasValue && previous > 0 ? N((a.Value / previous.Value - 1) * 100) : "—";
                    rows.Add([itemMap[id].Name + " / " + id, Labels.Name(itemMap[id].Stage), month.ToString("yyyy-MM"), N(bq), avgBuy.HasValue ? N(avgBuy.Value) : "—", N(sq),
                        avgSell.HasValue ? N(avgSell.Value) : "—", avgCost.HasValue ? N(avgCost.Value) : "—", sq == 0 ? "—" : N((s.Sum(x => x.Revenue) - s.Sum(x => x.Cost)) / sq), Change(avgBuy, pBuy), Change(avgSell, pSell), Change(avgCost, pCost)]);
                }
            }
            SaleTotals();
            var selected = buys.Where(x => x.Document.Date >= f.From).ToList();
            r.Totals.AddRange([new("شراء كجم", selected.Sum(x => x.Quantity)), new("قيمة مشتريات الفترة", selected.Sum(x => x.Total))]);
            r.Notices.Add("المقارنة لنفس رقم الصنف ومرحلته فقط؛ لا يُطرح سعر خام من سعر منتج تام. تغير السعر يقارن الشهر التقويمي السابق مباشرة، والشرطة تعني غياب كمية أو أساس موجب. شهر البداية الجزئي يقارن بياناته المختارة مع كامل الشهر السابق. الافتتاح ليس شراءً. العميل يرشح جانب البيع فقط؛ المورد يرشح الشراء ومصادر البيع.");
        }

        async Task ExpensesAndMonths()
        {
            var expenses = await db.Set<Expense>().AsNoTracking().Include(x => x.ExpenseCategory).Include(x => x.ClassificationReview).Where(x => x.Date >= f.From && x.Date <= f.To).ToListAsync();
            var corrections = await db.Set<FinancialCorrection>().AsNoTracking().IgnoreAutoIncludes().Include(x => x.Expense).ThenInclude(x => x!.ExpenseCategory)
                .Include(x => x.Expense).ThenInclude(x => x!.ClassificationReview)
                .Where(x => x.ExpenseId != null && x.Date >= f.From && x.Date <= f.To).ToListAsync();
            var movements = expenses.Select(x => (Id: x.Id, x.Date, x.Amount, Category: x.ExpenseCategory.Name, x.Description, State: ExpenseClassificationService.State(x), Kind: "أصلي"))
                .Concat(corrections.Select(x => (Id: x.ExpenseId!.Value, x.Date, x.Amount, Category: x.Expense!.ExpenseCategory.Name, x.Expense.Description, State: ExpenseClassificationService.State(x.Expense), Kind: "عكس بتاريخ التصحيح"))).ToList();
            var unresolved = await db.Set<Expense>().CountAsync(x => x.Correction == null && x.AccountingTreatment == null && x.ClassificationReview == null);
            var pendingOverhead = await db.Set<Expense>().CountAsync(x => x.Correction == null && (x.AccountingTreatment == ExpenseAccountingTreatment.SharedProductionOverhead
                || x.ClassificationReview != null && x.ClassificationReview.AccountingTreatment == ExpenseAccountingTreatment.SharedProductionOverhead));
            var cancelledDirect = await db.Set<ExpenseDirectCostLink>().CountAsync(x => x.Expense.Correction == null && x.Document.Status != DocumentStatus.Finalized);
            var directOperationIds = movements.Where(x => x.State.Treatment == ExpenseAccountingTreatment.DirectProduction).Select(x => x.State.OperationId).ToArray();
            var cancelledOperationIds = await db.Documents.Where(x => directOperationIds.Contains(x.Id) && x.Status != DocumentStatus.Finalized).Select(x => x.Id).ToListAsync();
            bool CompleteFor(DateOnly from, DateOnly to)
            {
                var events = movements.Where(x => x.Date >= from && x.Date <= to).ToList();
                return unresolved == 0 && pendingOverhead == 0 && cancelledDirect == 0
                    && !events.Where(x => x.State.Treatment == null || x.State.Treatment == ExpenseAccountingTreatment.SharedProductionOverhead).GroupBy(x => x.Id).Any(g => g.Sum(x => x.Amount) != 0)
                    && !events.Where(x => x.State.OperationId.HasValue && cancelledOperationIds.Contains(x.State.OperationId.Value)).GroupBy(x => x.Id).Any(g => g.Sum(x => x.Amount) != 0);
            }
            var complete = CompleteFor(f.From!.Value, f.To!.Value);
            decimal Period(DateOnly from, DateOnly to) => movements.Where(x => x.Date >= from && x.Date <= to && x.State.Treatment == ExpenseAccountingTreatment.PeriodOperating).Sum(x => x.Amount);
            decimal Unknown(DateOnly from, DateOnly to) => movements.Where(x => x.Date >= from && x.Date <= to && x.State.Treatment == null).Sum(x => x.Amount);
            r.Notices.Add($"مراجعة التصنيف على مستوى المصنع: {unresolved} مصروف نشط غير مصنف، {pendingOverhead} مصروف تصنيع عام غير موزع، {cancelledDirect} مصروف مباشر مرتبط بعملية ملغاة. المصروف غير المصنف يحتاج مراجعة؛ تكلفة التشغيل المباشر داخل COGS بالفعل ولا تُخصم ثانية. السياسة المعتمدة للمصاريف العامة غير محددة، ولا توزع تلقائياً.");
            r.Notices.Add("أصل أو عكس غير مصنف أو تصنيع عام غير موزع بصافي غير صفري في شهر يوقف نتيجة ذلك الشهر، حتى لو عُكس في شهر لاحق. انعدام صافي المبلغ عبر فترة أطول لا يعني اكتمال تصنيف كل شهر منفرد.");
            r.Notices.Add("المصروف الأصلي بتاريخ تسجيله وعكسه سالب بتاريخ التصحيح؛ لا يُحذف الأصل من شهره. إجمالي غير المصنف صافي حركات مسجلة وليس تكلفة فترة معتمدة أو صافي ربح نهائي. سجل النقد/البنك لا يثبت اكتمال جميع المصاريف المستحقة أو الأجور.");
            if (f.Section == "Expenses")
            {
                r.Columns = ["التاريخ", "رقم المصروف", "الفئة", "الوصف", "المستند المرتبط", "الحركة", "المبلغ الموقع", "المعالجة المحاسبية"];
                foreach (var e in movements.OrderBy(x => x.Date).ThenBy(x => x.Id))
                    rows.Add([e.Date.ToString("yyyy-MM-dd"), e.Id.ToString(), e.Category, e.Description, e.State.OperationId?.ToString() ?? "—", e.Kind, N(e.Amount), ExpenseClassificationService.Label(e.State.Treatment) + " · " + ExpenseClassificationService.StatusLabel(e.State.Status)]);
                r.Totals.AddRange([new("مصروفات أصلية مسجلة", expenses.Sum(x => x.Amount)), new("عكس مصروفات بتاريخ التصحيح", corrections.Sum(x => x.Amount)), new("صافي حركات غير مصنفة", Unknown(f.From!.Value, f.To!.Value)),
                    new("مصروفات فترة مصنفة (المعروف فقط)", Period(f.From.Value, f.To.Value)), new("مصروفات فترة معتمدة", complete ? Period(f.From.Value, f.To.Value) : null),
                    new("مصروف مباشر موثق داخل التشغيل — ليس خصماً آخر", movements.Where(x => x.State.Treatment == ExpenseAccountingTreatment.DirectProduction).Sum(x => x.Amount)),
                    new("مصروف تصنيع عام غير موزع بالفترة", movements.Where(x => x.State.Treatment == ExpenseAccountingTreatment.SharedProductionOverhead).Sum(x => x.Amount))]);
                return;
            }
            r.Columns = ["الشهر", "إيراد البيع", "COGS تاريخي", "مجمل الربح", "مصروفات فترة مصنفة (المعروف فقط — كل المصنع)", "صافي مصاريف مسجلة غير مصنفة (كل المصنع)", "نتيجة التشغيل حسب السجل المصنف", "ذمم عملاء حتى نهاية الفترة", "ذمم موردين حتى نهاية الفترة", "صافي تحصيل بالفترة"];
            var ledger = await db.Set<LedgerEntry>().AsNoTracking().Include(x => x.Party).Where(x => x.Date <= f.To).ToListAsync();
            var sliced = f.ItemId.HasValue || f.Stage.HasValue || f.SupplierId.HasValue || f.BatchId.HasValue;
            var month = new DateOnly(f.From!.Value.Year, f.From.Value.Month, 1);
            var last = new DateOnly(f.To!.Value.Year, f.To.Value.Month, 1);
            Rules.Require((last.Year - month.Year) * 12 + last.Month - month.Month <= 1200, "اختر فترة لا تتجاوز مائة سنة");
            decimal Receivable(DateOnly cutoff, PartyKind kind) => ledger.Where(x => x.Date <= cutoff && x.Party.Kind == kind && (!f.CustomerId.HasValue || kind != PartyKind.Customer || x.PartyId == f.CustomerId))
                .GroupBy(x => x.PartyId).Sum(g => Math.Max(0, g.Sum(x => x.Amount)));
            decimal Collected(DateOnly from, DateOnly to) => -ledger.Where(x => x.Date >= from && x.Date <= to && x.PaymentId != null && x.Party.Kind == PartyKind.Customer && (!f.CustomerId.HasValue || x.PartyId == f.CustomerId)).Sum(x => x.Amount);
            while (month <= last)
            {
                var end = month == new DateOnly(9999, 12, 1) ? DateOnly.MaxValue : month.AddMonths(1).AddDays(-1);
                if (end > f.To) end = f.To.Value;
                var begin = month < f.From ? f.From.Value : month;
                var sale = current.Where(x => x.Date >= begin && x.Date <= end).ToList(); var rev = sale.Sum(x => x.Revenue); var cost = sale.Sum(x => x.Cost);
                var period = Period(begin, end);
                rows.Add([month.ToString("yyyy-MM"), N(rev), N(cost), N(rev - cost), N(period), N(Unknown(begin, end)),
                    CompleteFor(begin, end) && !sliced && !f.CustomerId.HasValue ? N(rev - cost - period) : "غير متاح — مراجعة أو توزيع معلق", sliced ? "—" : N(Receivable(end, PartyKind.Customer)), sliced || f.CustomerId.HasValue ? "—" : N(Receivable(end, PartyKind.Supplier)), sliced ? "—" : N(Collected(begin, end))]);
                if (month == last) break;
                month = month.AddMonths(1);
            }
            SaleTotals();
            var periodTotal = Period(f.From!.Value, f.To!.Value);
            r.Totals.AddRange([new("صافي مصروفات مسجلة غير مصنفة — كل المصنع", Unknown(f.From.Value, f.To.Value)), new("مصروفات فترة مصنفة (المعروف فقط) — كل المصنع", periodTotal),
                new("مصروفات فترة معتمدة", complete && !sliced && !f.CustomerId.HasValue ? periodTotal : null), new("نتيجة التشغيل", complete && !sliced && !f.CustomerId.HasValue ? current.Sum(x => x.Revenue - x.Cost) - periodTotal : null),
                new("ذمم العملاء حتى تاريخ النهاية", sliced ? null : Receivable(f.To.Value, PartyKind.Customer)), new("ذمم الموردين حتى تاريخ النهاية", sliced || f.CustomerId.HasValue ? null : Receivable(f.To.Value, PartyKind.Supplier)),
                new("صافي التحصيل — نقد/بنك/شيك مصروف", sliced ? null : Collected(f.From.Value, f.To.Value))]);
            if (!f.CustomerId.HasValue) r.Totals.Add(new("قيمة مخزون حالية للمصادر والأصناف المطابقة — ليست رصيد نهاية الشهر", stock.Sum(x => x.Cost)));
            r.Totals.Add(new("مصروف تصنيع عام غير موزع بالفترة — كل المصنع", movements.Where(x => x.State.Treatment == ExpenseAccountingTreatment.SharedProductionOverhead).Sum(x => x.Amount)));
            r.Notices.Add("نتيجة التشغيل، إن ظهرت، تساوي مجمل الربح ناقص مصروفات الفترة المصنفة مرة واحدة، حسب السجلات الحالية فقط؛ لا تثبت اكتمال المصاريف المستحقة أو صافي ربح محاسبي نهائي. البنود غير المصنفة والتصنيع العام غير الموزع توقف النتيجة المعتمدة حتى المراجعة. مراجعة تصنيف تاريخي تطبق التصنيف الحالي على تاريخ المصروف الأصلي مع حفظ دليل المراجعة، وليست إعادة إقفال فترة تاريخية.");
            r.Notices.Add("التحصيل مستقل عن الإيراد: صافي حركات تسوية العملاء بتاريخ دفتر الطرف، بما فيها عكس التحصيل؛ الشيك المعلق ليس تحصيلاً. الذمم تجمع الأرصدة المدينة الموجبة لكل طرف حتى نهاية الفترة؛ الأرصدة الدائنة ليست ذمماً. مصاريف المصنع العامة لا تنسب لصنف/مصدر/عميل دون سياسة؛ تُعرض منفصلة لكل المصنع ولا تؤثر في نتيجة الشريحة. الذمم والتحصيل غير متاحة لمرشحات المواد/المراحل/المصادر لعدم وجود أساس توزيع معتمد. مخزون غير مباع لا يُنسب إلى عميل.");
        }
    }
}
