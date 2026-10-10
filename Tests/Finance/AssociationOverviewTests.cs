using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Services;

namespace PlasticFactoryManagement.Tests.Finance;

public static class AssociationOverviewTests
{
    public static async Task Run(ApplicationDbContext db, IServiceProvider services, Action<bool, string> check)
    {
        var posting = services.GetRequiredService<AssociationService>();
        var reading = services.GetRequiredService<AssociationReadService>();
        var month = new DateOnly(2026, 10, 1);
        await posting.Create(new CreateAssociationViewModel { Name = "Monthly overview A", Date = month, Amount = 500, Months = 3, PayoutTurn = 2, PaymentDay = 31 });
        await posting.Create(new CreateAssociationViewModel { Name = "Monthly overview B", Date = month, Amount = 200, Months = 2, PayoutTurn = 1, PaymentDay = 10 });
        var association = await db.Set<SavingAssociation>().Include(x => x.Installments).SingleAsync(x => x.Name == "Monthly overview A");
        var first = association.Installments.Single(x => x.Period == 1);
        var second = association.Installments.Single(x => x.Period == 2);
        await posting.PayInstallment(first.Id, 250, month.AddDays(7), Guid.NewGuid());
        await posting.PayInstallment(second.Id, 500, month.AddDays(7), Guid.NewGuid());
        var overview = await reading.Overview(month, month.AddDays(7));
        check(overview.MonthCount == 2 && overview.MonthTotal == 700, "association month summary counts all scheduled associations");
        check(overview.MonthPaid == 250 && overview.MonthRemaining == 450 && overview.UnpaidCount == 2, "association month summary separates partial payments and future prepayments");
        check(overview.NextDue!.DueDate == new DateOnly(2026, 10, 10), "association summary finds next unpaid due date");
        var card = overview.Associations.Single(x => x.Id == association.Id);
        check(card.PayoutTurn == 2 && card.Installments.Single(x => x.Period == 2).DueDate == new DateOnly(2026, 11, 30), "association card preserves own turn and clamped due dates");
        await posting.PayInstallment(first.Id, 250, month.AddDays(7), Guid.NewGuid());
        overview = await reading.Overview(month, month.AddDays(7), page: 2, focusId: association.Id);
        check(overview.MonthRemaining == 200 && overview.UnpaidCount == 1, "association full payment refreshes remaining monthly obligations");
        check(overview.Associations.Any(x => x.Id == association.Id) && overview.MonthCount == 2, "association focus and pagination do not change monthly totals");
    }
}

