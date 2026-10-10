using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class ProductionStageService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Save(EditProductionStageViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name), "الاسم مطلوب");
        var s = f.Id == 0 ? new ProductionStage() : await db.Set<ProductionStage>().SingleAsync(x => x.Id == f.Id);
        if (f.Id == 0)
            db.Add(s);
        s.Name = f.Name;
        s.IsActive = f.IsActive;
        await db.SaveChangesAsync();
        return s.Id;
    });
}
