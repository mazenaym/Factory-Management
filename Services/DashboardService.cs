using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class DashboardService(ApplicationDbContext db)
{
    public async Task<Dictionary<string, decimal>> Dashboard(DateOnly from, DateOnly to)
    {
        var docs = db.Documents.Where(x => x.Status == DocumentStatus.Finalized && x.Date >= from && x.Date <= to);
        var production = docs.Where(x => x.Kind == DocumentKind.Production || x.Kind == DocumentKind.Sorting);
        var input = await production.SumAsync(x => x.InputKg);
        var good = await db.Set<MaterialDocumentLine>().Where(x => production.Select(d => d.Id).Contains(x.DocumentId) && x.Item.Stage != MaterialStage.SellableWaste).SumAsync(x => x.Quantity);
        return new()
        {
            ["قيمة المشتريات"] = await docs.Where(x => x.Kind == DocumentKind.Purchase).SumAsync(x => x.Total),
            ["شراء كجم"] = await docs.Where(x => x.Kind == DocumentKind.Purchase).SumAsync(x => x.InputKg),
            ["قيمة المبيعات"] = await docs.Where(x => x.Kind == DocumentKind.Sale).SumAsync(x => x.Total),
            ["بيع كجم"] = await docs.Where(x => x.Kind == DocumentKind.Sale).SumAsync(x => x.OutputKg),
            ["التحصيلات"] = await db.Set<PartyPayment>().Where(x => !x.Cancelled && x.Party.Kind == PartyKind.Customer && x.Date >= from && x.Date <= to).SumAsync(x => x.Amount),
            ["المصروفات"] = await db.Set<Expense>().Where(x => x.Date >= from && x.Date <= to).SumAsync(x => x.Amount)
                + await db.Set<FinancialCorrection>().Where(x => x.ExpenseId != null && x.Date >= from && x.Date <= to).SumAsync(x => x.Amount),
            ["تكاليف التشغيل"] = await production.SumAsync(x => x.DirectCost),
            ["المخزون الحالي كجم"] = await MaterialStockQuery.Balances(db).SumAsync(x => x.Quantity),
            ["هالك قابل للبيع كجم"] = await MaterialStockQuery.Balances(db).Where(x => x.Stage == MaterialStage.SellableWaste).SumAsync(x => x.Quantity),
            ["مستحق على العملاء"] = await db.Set<LedgerEntry>().Where(x => x.Party.Kind == PartyKind.Customer).SumAsync(x => x.Amount),
            ["مستحق للموردين"] = await db.Set<LedgerEntry>().Where(x => x.Party.Kind == PartyKind.Supplier).SumAsync(x => x.Amount),
            ["مدخلات التصنيع والفرز كجم"] = input,
            ["الناتج الجيد كجم"] = good,
            ["نسبة الناتج الجيد %"] = input > 0 ? good / input * 100 : 0,
            ["الهالك المستبعد كجم"] = await production.SumAsync(x => x.WasteKg),
            ["السلف المتبقية"] = await db.Set<WorkerAdvance>().Where(x => x.Correction == null).SumAsync(x => x.Amount - x.DeductedAmount),
            ["صافي أجور الفترة"] = await db.Set<PayrollLine>().Where(x => x.Payroll.Start >= from && x.Payroll.Start <= to).SumAsync(x => x.Net)
        };
    }
}
