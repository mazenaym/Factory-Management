using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public static class MaterialValidation
{
    public static async Task Line(ApplicationDbContext db, int itemId, decimal quantity, decimal unitPrice)
    {
        Rules.Weight(quantity);
        Rules.Require(unitPrice >= 0 && unitPrice <= 999999 && decimal.Round(unitPrice, 4) == unitPrice, "سعر الوحدة غير صحيح");
        Rules.Require(await db.Items.AnyAsync(x => x.Id == itemId && x.IsActive), "اختر مادة نشطة");
    }
}
