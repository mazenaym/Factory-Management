using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class AssociationService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Create(CreateAssociationViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(f.Amount > 0 && f.Months is >= 1 and <= 120 && f.PayoutTurn >= 1 && f.PayoutTurn <= f.Months && f.PaymentDay is >= 1 and <= 31 && !string.IsNullOrWhiteSpace(f.Name), "بيانات الجمعية غير صحيحة");
        Rules.Amount(f.Amount);
        var a = new SavingAssociation
        {
            Name = f.Name,
            MonthlyAmount = f.Amount,
            Start = f.Date,
            Months = f.Months,
            PayoutTurn = f.PayoutTurn,
            PaymentDay = f.PaymentDay
        };
        db.Add(a);
        for (int i = 0; i < f.Months; i++)
        {
            var month = new DateOnly(f.Date.Year, f.Date.Month, 1).AddMonths(i);
            a.Installments.Add(new AssociationInstallment { Period = i + 1, DueDate = new DateOnly(month.Year, month.Month, Math.Min(f.PaymentDay, DateTime.DaysInMonth(month.Year, month.Month))), Amount = f.Amount });
        }

        return 0;
    });
    private static DateOnly DueDate(DateOnly start, int period, int day)
    {
        var month = new DateOnly(start.Year, start.Month, 1).AddMonths(period - 1);
        return new DateOnly(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));
    }

    private static void CheckVersion(AuditedEntity entity, string version) =>
        Rules.Require(Convert.ToBase64String(entity.Version) == version, "البيانات اتغيرت بعد فتح الصفحة. افتحها من جديد وراجع التغيير.");

    private void Touch(AuditedEntity entity) => db.Entry(entity).Property(x => x.UpdatedAt).IsModified = true;

    public Task<int> Edit(EditAssociationViewModel input) => posting.Atomic(async () =>
    {
        var association = await db.Set<SavingAssociation>().AsSplitQuery().Include(x => x.Installments).ThenInclude(x => x.Payments).SingleOrDefaultAsync(x => x.Id == input.Id);
        Rules.Require(association != null, "الجمعية غير موجودة أو محذوفة");
        CheckVersion(association!, input.Version);
        Rules.Require(!string.IsNullOrWhiteSpace(input.Name) && input.Name.Length <= 160 && input.MonthlyAmount > 0
            && input.Months is >= 1 and <= 120 && input.PayoutTurn >= 1 && input.PayoutTurn <= input.Months
            && input.PaymentDay is >= 1 and <= 31 && input.Start.Year <= 9989, "راجع اسم الجمعية والمبلغ وعدد الأدوار وموعد البداية والدفع");
        Rules.Amount(input.MonthlyAmount);
        var removed = association!.Installments.Where(x => x.Period > input.Months).ToList();
        Rules.Require(!removed.Any(x => x.Payments.Count > 0), "لا يمكن تقليل المدة فوق أدوار عليها دفعات. راجع كل قسط واحذفه منفرداً لو ده المطلوب.");
        foreach (var installment in removed) installment.IsDeleted = true;
        if (input.ApplyToUnpaid)
        {
            foreach (var installment in association.Installments.Where(x => !x.IsDeleted && x.Payments.Count == 0))
            {
                installment.Amount = input.MonthlyAmount;
                installment.DueDate = DueDate(input.Start, installment.Period, input.PaymentDay);
            }
        }
        // Deleted rounds retain their identities and are restored only through the trash screen.
        var existingPeriods = await db.Set<AssociationInstallment>().IgnoreQueryFilters().Where(x => x.SavingAssociationId == input.Id).Select(x => x.Period).ToListAsync();
        for (var period = association.Months + 1; period <= input.Months; period++)
            if (!existingPeriods.Contains(period))
                association.Installments.Add(new AssociationInstallment { Period = period, Amount = input.MonthlyAmount, DueDate = DueDate(input.Start, period, input.PaymentDay) });
        association.Name = input.Name.Trim();
        association.MonthlyAmount = input.MonthlyAmount;
        association.Start = input.Start;
        association.Months = input.Months;
        association.PayoutTurn = input.PayoutTurn;
        association.PaymentDay = input.PaymentDay;
        Touch(association);
        return association.Id;
    });

    public Task<int> EditInstallment(EditAssociationInstallmentViewModel input) => posting.Atomic(async () =>
    {
        var installment = await db.Set<AssociationInstallment>().Include(x => x.Payments).Include(x => x.SavingAssociation).SingleOrDefaultAsync(x => x.Id == input.Id);
        Rules.Require(installment != null, "القسط غير موجود أو محذوف");
        CheckVersion(installment!, input.Version);
        Rules.Amount(input.Amount);
        Rules.Require(input.Amount > 0 && input.Amount >= installment!.Payments.Where(p => p.Correction == null).Sum(x => x.Amount), "مبلغ القسط لازم يكون موجب ومش أقل من المدفوع بالفعل");
        Rules.Require(input.DueDate != default, "حدد موعد القسط");
        installment!.Amount = input.Amount;
        installment.DueDate = input.DueDate;
        Touch(installment);
        Touch(installment.SavingAssociation);
        return installment.SavingAssociationId;
    });

    public Task<int> Delete(int id, string version, bool installmentOnly) => posting.Atomic(async () =>
    {
        if (installmentOnly)
        {
            var installment = await db.Set<AssociationInstallment>().Include(x => x.SavingAssociation).SingleOrDefaultAsync(x => x.Id == id);
            Rules.Require(installment != null, "القسط غير موجود أو محذوف بالفعل");
            CheckVersion(installment!, version);
            installment!.IsDeleted = true;
            Touch(installment.SavingAssociation);
            return installment.SavingAssociationId;
        }
        var association = await db.Set<SavingAssociation>().SingleOrDefaultAsync(x => x.Id == id);
        Rules.Require(association != null, "الجمعية غير موجودة أو محذوفة بالفعل");
        CheckVersion(association!, version);
        association!.IsDeleted = true;
        return association.Id;
    });

    public Task<int> Restore(int id, bool installmentOnly) => posting.Atomic(async () =>
    {
        if (installmentOnly)
        {
            var installment = await db.Set<AssociationInstallment>().IgnoreQueryFilters().Include(x => x.SavingAssociation).SingleOrDefaultAsync(x => x.Id == id && x.IsDeleted);
            Rules.Require(installment != null && !installment.SavingAssociation.IsDeleted, "استرجع الجمعية أولاً، أو راجع إن القسط موجود في المحذوفات");
            Rules.Require(installment!.Period <= installment.SavingAssociation.Months, "زود مدة الجمعية لتشمل رقم الدور ده قبل استرجاعه");
            installment.IsDeleted = false;
            Touch(installment.SavingAssociation);
            return installment.SavingAssociationId;
        }
        var association = await db.Set<SavingAssociation>().IgnoreQueryFilters().SingleOrDefaultAsync(x => x.Id == id && x.IsDeleted);
        Rules.Require(association != null, "الجمعية مش موجودة في المحذوفات");
        association!.IsDeleted = false;
        return association.Id;
    });

    public Task<int> PayInstallment(int id, decimal amount, DateOnly date, Guid requestKey) => posting.Idempotent(requestKey, "AssociationPayment", new
    { id, Amount = amount.ToString("G29", System.Globalization.CultureInfo.InvariantCulture), date }, async () =>
    {
        var i = await db.Set<AssociationInstallment>().Include(x => x.Payments).Include(x => x.SavingAssociation).SingleOrDefaultAsync(x => x.Id == id);
        Rules.Require(i != null, "القسط غير موجود أو محذوف");
        Rules.Amount(amount);
        Rules.Require(amount > 0 && amount <= i!.Amount - i.Payments.Where(p => p.Correction == null).Sum(x => x.Amount), "المبلغ أكبر من المتبقي أو غير صحيح");
        Touch(i!);
        Touch(i!.SavingAssociation);
        i.Payments.Add(new AssociationPayment { Amount = amount, Date = date });
        return i.SavingAssociationId;
    });
}


