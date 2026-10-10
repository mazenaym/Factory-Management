using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Finance;

public static class AssociationEditingTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check, Func<Func<Task>, string, Task> reject)
    {
        var service = services.GetRequiredService<AssociationService>();
        await service.Create(new CreateAssociationViewModel { Name = "Editable association", Amount = 100, Date = new DateOnly(2026, 10, 1), Months = 3, PayoutTurn = 2, PaymentDay = 10 });
        var id = await db.Set<SavingAssociation>().Where(x => x.Name == "Editable association").Select(x => x.Id).SingleAsync();
        async Task<SavingAssociation> Read()
        {
            db.ChangeTracker.Clear();
            return await db.Set<SavingAssociation>().AsSplitQuery().Include(x => x.Installments).ThenInclude(x => x.Payments).SingleAsync(x => x.Id == id);
        }
        EditAssociationViewModel Form(SavingAssociation a) => new() { Id = a.Id, Name = a.Name, MonthlyAmount = a.MonthlyAmount, Start = a.Start, Months = a.Months, PayoutTurn = a.PayoutTurn, PaymentDay = a.PaymentDay, Version = Convert.ToBase64String(a.Version) };
        var association = await Read();
        var firstId = association.Installments.Single(x => x.Period == 1).Id;
        var stale = Convert.ToBase64String(association.Version);
        await service.PayInstallment(firstId, 40, new DateOnly(2026, 10, 2), Guid.NewGuid());
        await reject(() => service.Delete(id, stale, false), "association delete rejects a preview predating a payment");
        var form = Form(await Read());
        form.Name = "Edited association";
        form.MonthlyAmount = 150;
        form.Months = 4;
        form.PayoutTurn = 3;
        form.PaymentDay = 12;
        await service.Edit(form);
        association = await Read();
        check(association.Name == "Edited association" && association.PayoutTurn == 3 && association.Installments.Count == 4, "association metadata and added rounds save");
        check(association.Installments.Single(x => x.Period == 2).Amount == 100 && association.Installments.Single(x => x.Period == 4).Amount == 150, "metadata editing preserves existing installment overrides");
        form = Form(association);
        form.MonthlyAmount = 200;
        form.PaymentDay = 15;
        form.ApplyToUnpaid = true;
        await service.Edit(form);
        association = await Read();
        check(association.Installments.Single(x => x.Period == 1).Amount == 100 && association.Installments.Single(x => x.Period == 2).Amount == 200 && association.Installments.Single(x => x.Period == 2).DueDate.Day == 15, "schedule update changes only completely unpaid rounds");
        var first = association.Installments.Single(x => x.Id == firstId);
        var installmentForm = new EditAssociationInstallmentViewModel { Id = firstId, Version = Convert.ToBase64String(first.Version), Amount = 30, DueDate = new DateOnly(2026, 10, 17) };
        await reject(() => service.EditInstallment(installmentForm), "installment cannot be reduced below its recorded payments");
        installmentForm.Amount = 120;
        await service.EditInstallment(installmentForm);
        association = await Read();
        first = association.Installments.Single(x => x.Id == firstId);
        check(first.Amount == 120 && first.DueDate.Day == 17 && first.Payments.Sum(x => x.Amount) == 40, "individual installment editing preserves payment history");
        await reject(() => service.EditInstallment(installmentForm), "stale installment edit rejected");
        association = await Read();
        first = association.Installments.Single(x => x.Id == firstId);
        var reader = services.GetRequiredService<AssociationReadService>();
        var monthBeforeDelete = await reader.Overview(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        await service.Delete(firstId, Convert.ToBase64String(first.Version), true);
        var monthAfterDelete = await reader.Overview(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        check(monthBeforeDelete.MonthTotal - monthAfterDelete.MonthTotal == 120 && monthBeforeDelete.MonthPaid - monthAfterDelete.MonthPaid == 40, "deleted installment is excluded from monthly totals and paid summary");
        check(!await db.Set<AssociationInstallment>().AnyAsync(x => x.Id == firstId) && !await db.Set<AssociationPayment>().AnyAsync(x => x.AssociationInstallmentId == firstId), "deleted installment and payments leave active summaries");
        check(await db.Set<AssociationPayment>().IgnoreQueryFilters().Where(x => x.AssociationInstallmentId == firstId).SumAsync(x => x.Amount) == 40, "deleted installment retains recoverable payment records");
        await service.Restore(firstId, true);
        var monthRestored = await reader.Overview(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 8));
        check(monthRestored.MonthTotal == monthBeforeDelete.MonthTotal && monthRestored.MonthPaid == monthBeforeDelete.MonthPaid, "restoring installment restores monthly totals exactly");
        association = await Read();
        check(association.Installments.Single(x => x.Id == firstId).Payments.Sum(x => x.Amount) == 40, "installment restore recovers original payments");
        var fourth = association.Installments.Single(x => x.Period == 4);
        await service.Delete(fourth.Id, Convert.ToBase64String(fourth.Version), true);
        association = await Read();
        await service.Delete(id, Convert.ToBase64String(association.Version), false);
        check(!await db.Set<SavingAssociation>().AnyAsync(x => x.Id == id) && !await db.Set<AssociationInstallment>().AnyAsync(x => x.SavingAssociationId == id) && !await db.Set<AssociationPayment>().AnyAsync(x => x.AssociationInstallmentId == firstId), "whole association deletion excludes all related active records");
        await reject(() => service.PayInstallment(firstId, 10, new DateOnly(2026, 10, 3), Guid.NewGuid()), "cannot pay a deleted association");
        await service.Restore(id, false);
        association = await Read();
        check(association.Installments.Count == 3 && association.Installments.Single(x => x.Id == firstId).Payments.Sum(x => x.Amount) == 40, "association restore preserves individually deleted rounds and payment history");
        await service.Restore(fourth.Id, true);
        await service.PayInstallment(fourth.Id, 10, new DateOnly(2026, 10, 3), Guid.NewGuid());
        form = Form(await Read());
        form.Months = 2;
        form.PayoutTurn = 2;
        await reject(() => service.Edit(form), "shortening cannot silently discard rounds with payments");
        check((await Read()).Installments.Count == 4, "failed schedule change leaves all rounds intact");
    }
}


