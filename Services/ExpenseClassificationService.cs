using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

public record ExpenseTreatmentState(ExpenseAccountingTreatment? Treatment, ExpenseAllocationStatus? Status, int? OperationId, int? BatchId);
public class ExpenseClassificationService(ApplicationDbContext db, PostingService posting)
{
    public static ExpenseTreatmentState State(Expense expense) => expense.ClassificationReview is { } review
        ? new(review.AccountingTreatment, review.AllocationStatus, review.DocumentId, review.InventoryBatchId)
        : new(expense.AccountingTreatment, expense.AllocationStatus, expense.DocumentId, expense.InventoryBatchId);
    public static string Label(ExpenseAccountingTreatment? treatment) => treatment switch
    {
        ExpenseAccountingTreatment.DirectProduction => "مصروف تشغيل مباشر", ExpenseAccountingTreatment.SharedProductionOverhead => "مصروف تصنيع عام",
        ExpenseAccountingTreatment.PeriodOperating => "مصروف عام على المصنع", _ => "غير مصنف — يحتاج مراجعة"
    };
    public static string StatusLabel(ExpenseAllocationStatus? status) => status switch
    {
        ExpenseAllocationStatus.IncludedInOperationCost => "داخل تكلفة التشغيل بالفعل — لا رسملة ثانية",
        ExpenseAllocationStatus.Unallocated => "غير موزع — سياسة التوزيع غير معتمدة",
        ExpenseAllocationStatus.NotApplicable => "مصروف فترة — لا يزيد المخزون", _ => "يحتاج مراجعة"
    };

    internal async Task<ExpenseAllocationStatus> Validate(ExpenseAccountingTreatment? treatment, int? operationId, int? batchId, decimal amount, string reference, bool confirmed, int? reviewedExpenseId = null)
    {
        Rules.Require(treatment.HasValue && Enum.IsDefined(treatment.Value), "اختر المعالجة المحاسبية صراحةً");
        if (treatment != ExpenseAccountingTreatment.DirectProduction)
        {
            Rules.Require(operationId == null && batchId == null && !confirmed, "العملية والدفعة وتأكيد التكلفة تخص مصروف التشغيل المباشر فقط");
            var existingKey = CostKey(reference);
            Rules.Require(existingKey.Length == 0 || !await db.Set<ExpenseDirectCostLink>().AnyAsync(x => x.CostKey == existingKey),
                "المرجع موثق داخل تكلفة تشغيل بالفعل؛ لا تسجله كمصروف فترة أو تصنيع عام مرة ثانية");
            if (!reviewedExpenseId.HasValue && existingKey.Length > 0)
                Rules.Require(!await db.Set<Expense>().AnyAsync(x => x.Reference.Trim().ToUpper() == existingKey), "مرجع المصروف مسجل بالفعل؛ استخدم العكس والمراجعة بدلاً من تكراره");
            return treatment == ExpenseAccountingTreatment.SharedProductionOverhead ? ExpenseAllocationStatus.Unallocated : ExpenseAllocationStatus.NotApplicable;
        }
        var operation = await db.Documents.SingleOrDefaultAsync(x => x.Id == operationId && x.Status == DocumentStatus.Finalized
            && (x.Kind == DocumentKind.Production || x.Kind == DocumentKind.Sorting));
        Rules.Require(operation != null, "المصروف المباشر يحتاج عملية فرز أو تصنيع معتمدة");
        Rules.Require(confirmed, "أكد أن المبلغ داخل تكلفة العملية بالفعل؛ التكلفة الإضافية تحتاج تصحيح تكلفة معتمداً ولا تضاف هنا");
        var key = CostKey(reference);
        Rules.Require(key.Length is > 0 and <= 100, "مرجع تكلفة مباشر ثابت مطلوب (حتى 100 حرف)؛ استخدم نفس المرجع لنفس المصروف");
        Rules.Require(!await db.Set<ExpenseDirectCostLink>().AnyAsync(x => x.CostKey == key), "مرجع التكلفة مرتبط بمصروف سابق؛ راجع السجل بدلاً من إنشاء نسخة أخرى");
        Rules.Require(!await db.Set<Expense>().AnyAsync(x => x.Id != reviewedExpenseId && x.Reference.Trim().ToUpper() == key),
            "المرجع مسجل في المصروفات بالفعل؛ راجع تصنيفه ولا توثقه داخل التشغيل بمصروف آخر");
        if (batchId.HasValue)
            Rules.Require(await db.Batches.AnyAsync(x => x.Id == batchId && (x.DocumentLine.DocumentId == operationId
                || db.Set<TransformationInput>().Any(i => i.DocumentId == operationId && i.BatchId == x.Id))), "الدفعة لا تخص مدخلات أو مخرجات العملية المختارة");
        var represented = await db.Set<ExpenseDirectCostLink>().Where(x => x.DocumentId == operationId && x.Expense.Correction == null).SumAsync(x => x.Expense.Amount);
        Rules.Require(represented + amount <= operation!.DirectCost, "المبلغ يتجاوز تكلفة التشغيل غير الموثقة بمصروفات؛ لا تسجل تكلفة موجودة مرة ثانية أو ترسمل تكلفة جديدة على عملية قديمة");
        return ExpenseAllocationStatus.IncludedInOperationCost;
    }
    internal static string CostKey(string reference) => (reference ?? "").Trim().ToUpperInvariant();
    internal void Link(Expense expense, int operationId, string reference) => db.Add(new ExpenseDirectCostLink { Expense = expense, DocumentId = operationId, CostKey = CostKey(reference) });

    public Task<int> Review(ReviewExpenseViewModel f) => posting.Idempotent(f.RequestKey, "ExpenseClassificationReview", new
    { f.Id, f.Version, f.AccountingTreatment, f.DocumentId, f.InventoryBatchId, f.Reference, f.ConfirmIncludedInOperationCost, f.Reason }, async () =>
    {
        var expense = await db.Set<Expense>().Include(x => x.ClassificationReview).SingleOrDefaultAsync(x => x.Id == f.Id);
        Rules.Require(expense != null && expense.AccountingTreatment == null && expense.ClassificationReview == null && expense.Correction == null, "تراجع المصروفات التاريخية غير المصنفة والنشطة فقط؛ المصروف المصنف يحتاج عكساً واستبدالاً موثقاً");
        Rules.Require(f.Version == Convert.ToBase64String(expense!.Version), RowVersionGuard.ConflictMessage);
        Rules.Require(expense.Amount > 0, "المصروف التاريخي غير صالح للمراجعة؛ راجع دليل المبلغ الأصلي");
        Rules.Amount(expense.Amount);
        Rules.Require(!string.IsNullOrWhiteSpace(f.Reason) && f.Reason.Length <= 1000, "سبب المراجعة مطلوب (حتى 1000 حرف)");
        var status = await Validate(f.AccountingTreatment, f.DocumentId, f.InventoryBatchId, expense.Amount, f.Reference, f.ConfirmIncludedInOperationCost, expense.Id);
        var review = new ExpenseClassificationReview { Expense = expense, AccountingTreatment = f.AccountingTreatment!.Value, AllocationStatus = status,
            DocumentId = f.DocumentId, InventoryBatchId = f.InventoryBatchId, Reason = f.Reason.Trim() };
        db.Add(review);
        if (f.AccountingTreatment == ExpenseAccountingTreatment.DirectProduction) Link(expense, f.DocumentId!.Value, f.Reference);
        await db.SaveChangesAsync();
        return expense.Id;
    });
}
