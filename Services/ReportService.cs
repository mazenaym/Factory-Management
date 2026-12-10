using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class ReportService(ApplicationDbContext db)
{
    static string N(decimal v) => v.ToDisplayNumber();
    public async Task<ReportPageViewModel> Get(string type, DateOnly? from, DateOnly? to, int page, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null, int pageSize = 50)
    {
        var r = new ReportPageViewModel
        {
            Type = type,
            Title = Labels.Name(type),
            Page = Math.Max(1, page)
        };
        var start = from ?? DateOnly.MinValue;
        var end = to ?? DateOnly.MaxValue;
        var skip = (r.Page - 1) * pageSize;
        var docs = db.Documents.Where(x => x.Date >= start && x.Date <= end && x.Status == DocumentStatus.Finalized && (!partyId.HasValue || x.PartyId == partyId) && (q == null || x.Number.Contains(q)));
        switch (type)
        {
            case "Sale":
                r.Columns = ["المستند", "التاريخ", "العميل", "بيع كجم", "إيراد البيع ج.م", "تكلفة البضاعة المباعة ج.م", "مجمل الربح ج.م", "هامش الربح %"];
                var saleLines = db.Set<MaterialDocumentLine>().Where(x => docs.Any(d => d.Id == x.DocumentId && d.Kind == DocumentKind.Sale)
                    && (!itemId.HasValue || x.ItemId == itemId));
                // TASK-055: finalized sales returns dated in the period (same party / item filter) are shown and netted.
                var returnLines = db.Set<DocumentReturnLine>().Where(x => x.DocumentLine.Document.Kind == DocumentKind.SaleReturn && x.DocumentLine.Document.Status == DocumentStatus.Finalized
                    && x.DocumentLine.Document.Date >= start && x.DocumentLine.Document.Date <= end && (!partyId.HasValue || x.DocumentLine.Document.PartyId == partyId) && (!itemId.HasValue || x.DocumentLine.ItemId == itemId));
                r.SalesSummary = new SaleCostSummaryViewModel
                {
                    Revenue = await saleLines.SumAsync(x => x.Total),
                    CostOfGoodsSold = await saleLines.SelectMany(x => x.Allocations).SumAsync(x => x.Cost),
                    ReturnedRevenue = q == null ? await returnLines.SumAsync(x => (decimal?)x.DocumentLine.Total) ?? 0 : 0,
                    ReturnedCost = q == null ? await returnLines.SumAsync(x => (decimal?)x.Cost) ?? 0 : 0
                };
                var saleRows = await saleLines.GroupBy(x => new { x.DocumentId, x.Document.Number, x.Document.Date, Customer = x.Document.Party!.Name })
                    .Select(g => new { g.Key.DocumentId, g.Key.Number, g.Key.Date, g.Key.Customer, Kg = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Total) })
                    .OrderByDescending(x => x.Date).ThenByDescending(x => x.DocumentId).Skip(skip).Take(pageSize).ToListAsync();
                var saleIds = saleRows.Select(x => x.DocumentId).ToArray();
                var pageCosts = await saleLines.Where(x => saleIds.Contains(x.DocumentId)).SelectMany(x => x.Allocations)
                    .GroupBy(x => x.DocumentLine.DocumentId).Select(g => new { Id = g.Key, Cost = g.Sum(x => x.Cost) }).ToDictionaryAsync(x => x.Id, x => x.Cost);
                r.ActionLabel = "تفاصيل البيع";
                foreach (var saleRow in saleRows)
                {
                    var summary = new SaleCostSummaryViewModel { Revenue = saleRow.Revenue, CostOfGoodsSold = pageCosts.GetValueOrDefault(saleRow.DocumentId) };
                    r.ActionLinks[r.Rows.Count] = "/Sales/Details/" + saleRow.DocumentId;
                    r.Rows.Add([saleRow.Number, saleRow.Date.ToString("yyyy-MM-dd"), saleRow.Customer, N(saleRow.Kg),
                        summary.Revenue.ToDisplayNumber(), summary.CostOfGoodsSold.ToDisplayNumber(), summary.GrossProfit.ToDisplayNumber(),
                        summary.GrossMarginPercentage?.ToDisplayNumber() ?? "—"]);
                }
                break;
            case "Purchase":
            case "Production":
            case "Sorting":
                r.Columns = ["المستند", "التاريخ", "الطرف / المرحلة", "مدخلات كجم", "مخرجات كجم", "هالك كجم", "القيمة / التكلفة", "تكلفة تشغيل", "نسبة الناتج الجيد %"];
                var kind = type == "Waste" ? (DocumentKind? )null : Enum.Parse<DocumentKind>(type);
                var query = docs.Include(x => x.Party).Include(x => x.ProductionStage).Include(x => x.Lines).ThenInclude(x => x.Item).Where(x => (kind == null ? x.Kind == DocumentKind.Sorting || x.Kind == DocumentKind.Production : x.Kind == kind) && (!itemId.HasValue || x.Lines.Any(l => l.ItemId == itemId)));
                foreach (var d in await query.OrderByDescending(x => x.Id).Skip(skip).Take(pageSize).ToListAsync())
                    r.Rows.Add([d.Number, d.Date.ToString(), d.Party?.Name ?? d.ProductionStage?.Name ?? "", N(d.InputKg), N(d.OutputKg), N(d.WasteKg), N(d.Total), N(d.DirectCost), N(d.InputKg == 0 ? 0 : d.Lines.Where(x => x.Item.Stage != MaterialStage.SellableWaste).Sum(x => x.Quantity) / d.InputKg * 100)]);
                break;
            case "Waste":
                r.Columns = ["المستند", "التاريخ", "مدخلات كجم", "ناتج جيد كجم", "هالك قابل للبيع كجم", "هالك مستبعد كجم", "نسبة الهالك الكلي %"];
                foreach (var d in await docs.Include(x => x.Lines).ThenInclude(x => x.Item).Where(x => x.Kind == DocumentKind.Sorting || x.Kind == DocumentKind.Production).OrderByDescending(x => x.Id).Skip(skip).Take(pageSize).ToListAsync())
                {
                    var sellable = d.Lines.Where(x => x.Item.Stage == MaterialStage.SellableWaste).Sum(x => x.Quantity);
                    r.Rows.Add([d.Number, d.Date.ToString(), N(d.InputKg), N(d.OutputKg - sellable), N(sellable), N(d.WasteKg), N(d.InputKg > 0 ? (d.WasteKg + sellable) / d.InputKg * 100 : 0)]);
                }

                var revenue = await db.Set<MaterialDocumentLine>().Where(x => x.Document.Kind == DocumentKind.Sale && x.Document.Status == DocumentStatus.Finalized && x.Item.Stage == MaterialStage.SellableWaste && x.Document.Date >= start && x.Document.Date <= end).SumAsync(x => x.Total);
                r.Rows.Add(["إيراد بيع الهالك خلال الفترة (ج.م)", N(revenue), "", "", "", "", ""]);
                break;
            case "Inventory":
                r.Columns = ["المادة", "الرصيد كجم", "قيمة المخزون ج.م", "متوسط التكلفة / كجم"];
                var inventory = await MaterialStockQuery.Balances(db).Where(x => (!itemId.HasValue || x.ItemId == itemId) && (q == null || x.Name.Contains(q)))
                    .OrderBy(x => x.Name).ThenBy(x => x.ItemId).Skip(skip).Take(pageSize).ToListAsync();
                foreach (var i in inventory)
                    r.Rows.Add([i.Name, N(i.Quantity), N(i.Cost), N(i.Quantity == 0 ? 0 : i.Cost / i.Quantity)]);
                break;
            case "Balances":
                r.Columns = ["الطرف", "النوع", "الرصيد المستحق"];
                var balances = await db.Set<LedgerEntry>().Where(x => (!partyId.HasValue || x.PartyId == partyId) && (q == null || x.Party.Name.Contains(q)) && x.Date <= end).GroupBy(x => new { x.PartyId, x.Party.Name, x.Party.Kind }).Select(g => new { g.Key.Name, g.Key.Kind, Amount = g.Sum(x => x.Amount) }).OrderBy(x => x.Name).Skip(skip).Take(pageSize).ToListAsync();
                foreach (var b in balances)
                    r.Rows.Add([b.Name, Labels.Name(b.Kind), N(b.Amount)]);
                break;
            case "Expense":
                r.ExpenseCategories = await ExpenseSummaryQuery.Categories(db, start, end, categoryId, q);
                r.Columns = ["التاريخ", "الفئة", "الوصف", "المبلغ", "مرجع", "ملاحظات", "الحركة", "سبب العكس", "المستخدم", "وقت التنفيذ UTC", "المعالجة المحاسبية", "حالة التوزيع", "العملية", "الدفعة", "الوارد المرتبط"];
                var expenseOriginals = await db.Set<Expense>().AsNoTracking().Include(x => x.ExpenseCategory).Include(x => x.ClassificationReview)
                    .Where(x => x.Date >= start && x.Date <= end && (!categoryId.HasValue || x.ExpenseCategoryId == categoryId) && (q == null || x.Description.Contains(q))).ToListAsync();
                var expenseCorrections = await db.Set<FinancialCorrection>().AsNoTracking().IgnoreAutoIncludes().Include(x => x.Expense).ThenInclude(x => x!.ExpenseCategory)
                    .Include(x => x.Expense).ThenInclude(x => x!.ClassificationReview)
                    .Where(x => x.ExpenseId != null && x.Date >= start && x.Date <= end && (!categoryId.HasValue || x.Expense!.ExpenseCategoryId == categoryId) && (q == null || x.Expense!.Description.Contains(q))).ToListAsync();
                var expenseEvents = expenseOriginals.Select(x => new { Expense = x, x.Date, x.Amount, Reversal = false, Reason = "", User = x.CreatedBy, ExecutedAt = x.CreatedAt })
                    .Concat(expenseCorrections.Select(x => new { Expense = x.Expense!, x.Date, x.Amount, Reversal = true, x.Reason, User = x.CreatedBy, ExecutedAt = x.CreatedAt })).ToList();
                r.ActionLabel = "تفاصيل / مراجعة / عكس";
                foreach (var e in expenseEvents.OrderByDescending(x => x.Date).ThenByDescending(x => x.ExecutedAt).ThenByDescending(x => x.Expense.Id).Skip(skip).Take(pageSize))
                {
                    var state = ExpenseClassificationService.State(e.Expense);
                    r.ActionLinks[r.Rows.Count] = "/Expenses/Details/" + e.Expense.Id;
                    r.Rows.Add([e.Date.ToString(), e.Expense.ExpenseCategory.Name, e.Expense.Description, N(e.Amount), e.Expense.Reference, e.Expense.Notes,
                        e.Reversal ? "عكس" : e.Expense.Correction != null ? "أصلي — معكوس" : "أصلي", e.Reason, e.User, e.ExecutedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                        ExpenseClassificationService.Label(state.Treatment), ExpenseClassificationService.StatusLabel(state.Status), state.OperationId?.ToString() ?? "—", state.BatchId?.ToString() ?? "—", e.Expense.PurchaseDocumentId?.ToString() ?? "—"]);
                }
                r.Notices.Add("المصروفات التاريخية غير المصنفة تحتاج مراجعة موثقة؛ لا تُعامل كمصروف فترة تلقائياً. المصروف المباشر داخل تكلفة العملية بالفعل ولا يزيد المخزون ثانية. مصروف التصنيع العام غير موزع حتى اعتماد السياسة. العكس يظهر سالباً بتاريخ التصحيح ويحفظ الأصل.");
                break;
            case "Attendance":
                r.Columns = ["العامل", "اليوم", "الحالة", "نسبة اليوم", "ساعات إضافية"];
                r.ActionLabel = "تصحيح / سجل التعديلات";
                foreach (var a in await db.Set<Attendance>().Include(x => x.Worker).Where(x => x.Date >= start && x.Date <= end && (!workerId.HasValue || x.WorkerId == workerId)).OrderByDescending(x => x.Date).Skip(skip).Take(pageSize).ToListAsync())
                {
                    r.ActionLinks[r.Rows.Count] = "/Attendance/Edit/" + a.Id;
                    r.Rows.Add([a.Worker.Name, a.Date.ToString(), Labels.Name(a.Status), N(a.DayFraction), N(a.OvertimeHours)]);
                }
                break;
            case "Advance":
                r.Columns = ["العامل", "التاريخ", "السلفة الأصلية", "المخصوم", "المتبقي", "الحالة", "تاريخ العكس", "سبب العكس", "المستخدم", "وقت التنفيذ UTC"];
                foreach (var a in await db.Set<WorkerAdvance>().Include(x => x.Worker).Where(x => x.Date >= start && x.Date <= end && (!workerId.HasValue || x.WorkerId == workerId)).OrderByDescending(x => x.Date).Skip(skip).Take(pageSize).ToListAsync())
                {
                    r.ActionLinks[r.Rows.Count] = "/FinancialCorrections/Reverse?kind=WorkerAdvance&id=" + a.Id;
                    r.Rows.Add([a.Worker.Name, a.Date.ToString(), N(a.Amount), N(a.DeductedAmount), N(a.Correction == null ? a.Amount - a.DeductedAmount : 0), a.Correction == null ? "نشطة" : "معكوسة", a.Correction?.Date.ToString() ?? "", a.Correction?.Reason ?? "", a.Correction?.CreatedBy ?? "", a.Correction?.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") ?? ""]);
                }
                break;
            case "Payroll":
                r.Columns = ["كشف الأجور", "من", "إلى", "الحالة", "الصافي"];
                foreach (var p in await db.Set<Payroll>().Include(x => x.Lines).Where(x => x.Start >= start && x.Start <= end).OrderByDescending(x => x.Start).Skip(skip).Take(pageSize).ToListAsync())
                    r.Rows.Add([p.Number, p.Start.ToString(), p.End.ToString(), Labels.Name(p.Status), N(p.Lines.Sum(x => x.Net))]);
                break;
            case "Cheque":
                r.Columns = ["الرقم", "البنك", "الطرف", "الاتجاه", "الاستحقاق", "المبلغ", "الحالة"];
                foreach (var c in await db.Set<Cheque>().Include(x => x.Party).Where(x => x.DueDate >= start && x.DueDate <= end && (!partyId.HasValue || x.PartyId == partyId)).OrderBy(x => x.DueDate).Skip(skip).Take(pageSize).ToListAsync())
                    if (status == null || c.Status.ToString() == status)
                        r.Rows.Add([c.Number, c.Bank, c.Party.Name, c.Party.Kind == PartyKind.Customer ? "وارد" : "صادر", c.DueDate.ToString(), N(c.Amount), Labels.Name(c.Status)]);
                break;
            case "Association":
                r.Columns = ["الجمعية", "القسط", "الاستحقاق", "القيمة", "المدفوع", "الحالة"];
                foreach (var i in await db.Set<AssociationInstallment>().Include(x => x.SavingAssociation).Include(x => x.Payments).Where(x => x.DueDate >= start && x.DueDate <= end).OrderBy(x => x.DueDate).Skip(skip).Take(pageSize).ToListAsync())
                {
                    var paid = i.Payments.Where(p => p.Correction == null).Sum(x => x.Amount);
                    r.Rows.Add([i.SavingAssociation.Name, i.Period.ToString(), i.DueDate.ToString(), N(i.Amount), N(paid), paid >= i.Amount ? "مدفوع" : i.DueDate < BusinessClock.Today ? "متأخر" : i.DueDate == BusinessClock.Today ? "مستحق" : "قادم"]);
                }

                break;
            case "Prices":
                r.Columns = ["المادة", "الشهر", "شراء كجم", "متوسط شراء مرجح", "بيع كجم", "متوسط بيع مرجح", "فرق السعر", "تغير الشراء %", "تغير البيع %"];
                var lines = await db.Set<MaterialDocumentLine>().Where(x => x.Document.Status == DocumentStatus.Finalized && (x.Document.Kind == DocumentKind.Purchase || x.Document.Kind == DocumentKind.Sale) && x.Document.Date <= end && (!itemId.HasValue || x.ItemId == itemId)).Select(x => new { x.ItemId, x.Item.Name, x.Document.Date, x.Document.Kind, x.Quantity, x.UnitPrice }).ToListAsync();
                foreach (var material in lines.GroupBy(x => new { x.ItemId, x.Name }).OrderBy(x => x.Key.Name))
                {
                    decimal? previousBuy = null, previousSale = null;
                    foreach (var month in material.GroupBy(x => new { x.Date.Year, x.Date.Month }).OrderBy(x => x.Key.Year).ThenBy(x => x.Key.Month))
                    {
                        var buy = month.Where(x => x.Kind == DocumentKind.Purchase).ToList();
                        var sell = month.Where(x => x.Kind == DocumentKind.Sale).ToList();
                        var bq = buy.Sum(x => x.Quantity);
                        var sq = sell.Sum(x => x.Quantity);
                        decimal? bp = bq > 0 ? buy.Sum(x => x.Quantity * x.UnitPrice) / bq : null;
                        decimal? sp = sq > 0 ? sell.Sum(x => x.Quantity * x.UnitPrice) / sq : null;
                        var md = new DateOnly(month.Key.Year, month.Key.Month, 1);
                        if (md.AddMonths(1).AddDays(-1) >= start)
                            r.Rows.Add([material.Key.Name, md.ToString("yyyy-MM"), N(bq), bp.HasValue ? N(bp.Value) : "—", N(sq), sp.HasValue ? N(sp.Value) : "—", bp.HasValue && sp.HasValue ? N(sp.Value - bp.Value) : "—", bp.HasValue && previousBuy > 0 ? N((bp.Value / previousBuy.Value - 1) * 100) : "—", sp.HasValue && previousSale > 0 ? N((sp.Value / previousSale.Value - 1) * 100) : "—"]);
                        previousBuy = bp;
                        previousSale = sp;
                    }
                }

                r.Rows = r.Rows.Skip(skip).Take(pageSize).ToList();
                break;
            default:
                throw new BusinessException("تقرير غير موجود");
        }

        return r;
    }
}

