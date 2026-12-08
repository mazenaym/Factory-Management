using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Services;

public static class MaterialStockQuery
{
    // Current spendable balances from receipts eligible for the document date.
    // This is deliberately not a historical closing balance.
    public static IQueryable<MaterialStockViewModel> Balances(ApplicationDbContext db, DateOnly? date = null)
    {
        var eligible = db.Batches.AsNoTracking().Where(x => !date.HasValue || x.Date <= date.Value);
        return db.Items.AsNoTracking().Select(item => new MaterialStockViewModel
        {
            ItemId = item.Id, Code = item.Code, Name = item.Name, Stage = item.Stage, IsActive = item.IsActive,
            Quantity = eligible.Where(x => x.ItemId == item.Id).Sum(x => x.AvailableKg),
            Cost = eligible.Where(x => x.ItemId == item.Id).Sum(x => x.RemainingCost)
        });
    }
}
