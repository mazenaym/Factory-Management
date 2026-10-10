using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
public class SalesTraceabilityService(ApplicationDbContext db)
{
    public async Task<Dictionary<int, List<SaleSourceViewModel>>> Sources(int invoiceId)
    {
        var allocations = await db.Set<SalesBatchAllocation>().Include(x => x.Batch).Where(x => x.DocumentLine.DocumentId == invoiceId).ToListAsync();
        var result = new Dictionary<int, List<SaleSourceViewModel>>();
        foreach (var allocation in allocations)
        {
            var origins = await db.Set<BatchOrigin>().Include(x => x.SourceBatch).ThenInclude(x => x.DocumentLine).ThenInclude(x => x.Document).ThenInclude(x => x.Party).Where(x => x.BatchId == allocation.BatchId).OrderBy(x => x.SourceBatchId).ToListAsync();
            Rules.Require(origins.Count > 0, "أصول دفعة البيع مفقودة");
            var quantities = Rules.Allocate(allocation.Quantity, origins.Select(x => x.Quantity).ToArray());
            result[allocation.Id] = origins.Select((origin, i) => new SaleSourceViewModel { SourceBatchId = origin.SourceBatchId, BatchNumber = origin.SourceBatch.Number, PurchaseNumber = origin.SourceBatch.DocumentLine.Document.Number, OriginKind = origin.SourceBatch.DocumentLine.Document.Kind, SupplierName = origin.SourceBatch.DocumentLine.Document.Party?.Name ?? "", SoldKg = quantities[i] }).ToList();
        }

        return result;
    }
}
