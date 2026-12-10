using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ItemService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Save(EditItemViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name), "الاسم مطلوب");
        Rules.Require(!string.IsNullOrWhiteSpace(f.Code) && f.Code.Length <= 40 && Enum.IsDefined(f.Stage), "الكود والمرحلة مطلوبان");
        StockAlertService.ValidateThresholds(f.MinStockKg, f.ReorderKg);
        var item = f.Id == 0 ? new Item() : await db.Items.SingleOrDefaultAsync(x => x.Id == f.Id)
            ?? throw new BusinessException("المادة غير موجودة. افتح أحدث نسخة من السجل.");
        if (f.Id == 0)
            db.Add(item);
        else
        {
            RowVersionGuard.Apply(db, item, f.OriginalRowVersion);
            Rules.Require(item.Stage == f.Stage || !await db.Set<MaterialDocumentLine>().AnyAsync(x => x.ItemId == item.Id), "لا يمكن تغيير مرحلة مادة لها حركات؛ أضف مادة جديدة");
        }
        item.Name = f.Name;
        item.Code = f.Code.Trim();
        item.Category = f.Category;
        item.Stage = f.Stage;
        item.IsActive = f.IsActive;
        item.Notes = f.Notes;
        await db.SaveChangesAsync();
        await StockAlertService.SetLevel(db, item.Id, f.MinStockKg, f.ReorderKg);
        await db.SaveChangesAsync();
        return item.Id;
    });
}
