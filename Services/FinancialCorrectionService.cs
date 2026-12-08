using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;

public class FinancialCorrectionService(ApplicationDbContext db, PostingService posting, TreasuryService treasury, JournalPostingService journal, PeriodGuard periods)
{
    private sealed record Target(AuditedEntity Entity, DateOnly Date, decimal Amount, string Description, FinancialCorrection? Correction);

    private async Task<Target?> Load(FinancialCorrectionKind kind, int id)
    {
        switch (kind)
        {
            case FinancialCorrectionKind.Expense:
                var expense = await db.Set<Expense>().SingleOrDefaultAsync(x => x.Id == id);
                return expense == null ? null : new(expense, expense.Date, expense.Amount, expense.Description, expense.Correction);
            case FinancialCorrectionKind.WorkerAdvance:
                var advance = await db.Set<WorkerAdvance>().Include(x => x.Worker).SingleOrDefaultAsync(x => x.Id == id);
                return advance == null ? null : new(advance, advance.Date, advance.Amount, "سلفة " + advance.Worker.Name, advance.Correction);
            case FinancialCorrectionKind.AssociationPayment:
                var payment = await db.Set<AssociationPayment>().Include(x => x.AssociationInstallment).ThenInclude(x => x.SavingAssociation).SingleOrDefaultAsync(x => x.Id == id);
                return payment == null ? null : new(payment, payment.Date, payment.Amount, payment.AssociationInstallment.SavingAssociation.Name + " — الدور " + payment.AssociationInstallment.Period, payment.Correction);
            default:
                return null;
        }
    }

    private async Task<string?> AdvanceBlock(WorkerAdvance advance)
    {
        if (advance.DeductedAmount != 0 || await db.Set<AdvanceDeduction>().AnyAsync(x => x.WorkerAdvanceId == advance.Id))
            return "لا يمكن عكس سلفة خُصم منها في الأجور. يلزم تصحيح كشف الأجور المرتبط أولاً.";
        if (await db.Set<PayrollLine>().AnyAsync(x => x.WorkerId == advance.WorkerId && x.Payroll.Status == PayrollStatus.Draft
            && x.Payroll.End >= advance.Date && x.AdvanceDeduction > 0))
            return "السلفة مرتبطة بخصم في مسودة أجور. راجع المسودة قبل عكس السلفة.";
        return null;
    }

    public async Task<bool> Preview(ReverseFinancialViewModel input, bool preserveVersion = false)
    {
        var target = await Load(input.Kind, input.Id);
        if (target == null) return false;
        input.Description = target.Description;
        input.Amount = target.Amount;
        input.OriginalDate = target.Date;
        input.Correction = target.Correction;
        if (!preserveVersion) input.Version = Convert.ToBase64String(target.Entity.Version);
        input.BlockReason = target.Entity is WorkerAdvance advance ? await AdvanceBlock(advance) : null;
        return true;
    }

    public Task<int> Reverse(ReverseFinancialViewModel input) => posting.Idempotent(input.RequestKey, input.Kind + "Reversal",
        new { input.Kind, input.Id, input.Version, input.Date, input.Reason }, async () =>
        {
            Rules.Require(Enum.IsDefined(input.Kind), "نوع العملية غير صحيح");
            Rules.Require(!string.IsNullOrWhiteSpace(input.Reason) && input.Reason.Length <= 1000, "سجل سبب العكس (حتى ١٠٠٠ حرف)");
            var target = await Load(input.Kind, input.Id);
            Rules.Require(target != null, "العملية غير موجودة أو محذوفة. استرجعها أولاً إن كانت في المحذوفات.");
            Rules.Require(target!.Correction == null, "تم عكس هذه العملية بالفعل");
            Rules.Require(input.Version == Convert.ToBase64String(target.Entity.Version), "تغيرت العملية بعد فتح الصفحة. افتحها مجدداً وراجع البيانات.");
            Rules.Require(input.Date >= target.Date && input.Date <= BusinessClock.Today, "تاريخ العكس يجب أن يكون من تاريخ العملية وحتى اليوم");
            if (target.Entity is Expense or WorkerAdvance)
            {
                // TASK-052: the original must be in an open period and the correction date too.
                await periods.RequireOriginal(target.Date, target.Entity is Expense ? "المصروف" : "السلفة");
                await periods.Require(input.Date);
            }
            if (target.Entity is WorkerAdvance advance)
            {
                var blocked = await AdvanceBlock(advance);
                Rules.Require(blocked == null, blocked ?? "");
            }
            var correction = new FinancialCorrection { Date = input.Date, Amount = -target.Amount, Reason = input.Reason.Trim() };
            switch (target.Entity)
            {
                case Expense expense:
                    correction.ExpenseId = expense.Id;
                    await treasury.ReverseSource(db.Set<CashTransaction>().Where(x => x.ExpenseId == expense.Id), input.Date, input.Reason);
                    await journal.ReverseExpense(expense, input.Date, input.Reason);
                    break;
                case WorkerAdvance workerAdvance:
                    correction.WorkerAdvanceId = workerAdvance.Id;
                    await treasury.ReverseSource(db.Set<CashTransaction>().Where(x => x.WorkerAdvanceId == workerAdvance.Id), input.Date, input.Reason);
                    await journal.ReverseAdvance(workerAdvance, input.Date, input.Reason);
                    break;
                case AssociationPayment payment:
                    correction.AssociationPaymentId = payment.Id;
                    // Invalidate installment/association edit and delete previews too.
                    db.Entry(payment.AssociationInstallment).Property(x => x.UpdatedAt).IsModified = true;
                    db.Entry(payment.AssociationInstallment.SavingAssociation).Property(x => x.UpdatedAt).IsModified = true;
                    break;
            }
            db.Entry(target.Entity).Property(nameof(AuditedEntity.UpdatedAt)).IsModified = true;
            db.Add(correction);
            await db.SaveChangesAsync();
            return correction.Id;
        });
}
