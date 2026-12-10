using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// Shared read access to the normalized document tables. Posting remains feature-specific.
public class DocumentReadService(ApplicationDbContext db)
{
    public async Task<List<MaterialDocument>> List(DocumentKind kind, DateOnly? from, DateOnly? to, string? q, int page, int pageSize = 50)
    {
        var query = db.Documents.Include(x => x.Party).Include(x => x.ProductionStage).AsNoTracking().Where(x => x.Kind == kind);
        if (from.HasValue)
            query = query.Where(x => x.Date >= from);
        if (to.HasValue)
            query = query.Where(x => x.Date <= to);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.Number.Contains(q) || x.Party != null && x.Party.Name.Contains(q));
        return await query.OrderByDescending(x => x.Id).Skip((Math.Max(1, page) - 1) * pageSize).Take(pageSize).ToListAsync();
    }

    public Task<MaterialDocument?> Details(int id, DocumentKind kind) => db.Documents.AsNoTracking().AsSplitQuery().Include(x => x.Party).Include(x => x.ProductionStage).Include(x => x.Lines).ThenInclude(x => x.Item).Include(x => x.Lines).ThenInclude(x => x.Allocations).ThenInclude(x => x.Batch).Include(x => x.Inputs).ThenInclude(x => x.Batch).ThenInclude(x => x.Item).SingleOrDefaultAsync(x => x.Id == id && x.Kind == kind);
    public Task<List<InventoryBatch>> Batches(int id) => db.Batches.Include(x => x.Item).Where(x => x.DocumentLine.DocumentId == id).ToListAsync();
    public Task<List<PartyPayment>> Payments(int id) => db.Set<PartyPayment>().Where(x => x.DocumentId == id).ToListAsync();
    // TASK-054: gross / discount / net, payment term, due date and credit override of a sale or purchase.
    // Documents posted before TASK-054 have no commercial row: zero discount, cash, due on the document date.
    public async Task<DocumentCommercialViewModel> Commercial(MaterialDocument document)
    {
        var terms = await db.Set<DocumentCommercialTerms>().AsNoTracking().Include(x => x.PaymentTerm).SingleOrDefaultAsync(x => x.DocumentId == document.Id);
        var lineIds = document.Lines.Select(x => x.Id).ToList();
        return new DocumentCommercialViewModel
        {
            Terms = terms,
            TermName = terms?.PaymentTerm?.Name ?? "نقدي",
            Lines = await db.Set<DocumentLineCommercial>().AsNoTracking().Where(x => lineIds.Contains(x.DocumentLineId)).ToDictionaryAsync(x => x.DocumentLineId),
            Gross = terms?.GrossTotal ?? document.Total,
            Discount = terms?.DiscountTotal ?? 0,
            Net = document.Total,
            DueDate = terms?.DueDate ?? document.Date
        };
    }
}
