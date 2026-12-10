using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;

namespace PlasticFactoryManagement.Services;
// TASK-054 price lists, payment terms, party terms and discount limits (master data; Admin/Owner only).
// Posted lines keep their own UnitPrice and ListUnitPrice snapshot, so editing a list never changes posted documents.
public class PriceListService(ApplicationDbContext db, PostingService posting)
{
    public Task<int> Save(EditPriceListViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name) && f.Name.Trim().Length <= 120, "اسم القائمة مطلوب (حتى 120 حرفاً)");
        Rules.Require(Enum.IsDefined(f.Kind), "اختر نوع القائمة");
        Rules.Require(f.ValidFrom == null || f.ValidTo == null || f.ValidFrom <= f.ValidTo, "تاريخ بداية السريان بعد تاريخ النهاية");
        Rules.Require(f.Rows.Count <= 1000, "الحد الأقصى 1000 سطر في الحفظ الواحد");
        Rules.Require(!await db.Set<PriceList>().AnyAsync(x => x.Name == f.Name.Trim() && x.Id != f.Id), "يوجد قائمة أسعار بنفس الاسم");
        var list = f.Id == 0 ? new PriceList() : await db.Set<PriceList>().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == f.Id)
            ?? throw new BusinessException("قائمة الأسعار غير موجودة. افتح أحدث نسخة.");
        if (f.Id == 0) db.Add(list);
        else
        {
            RowVersionGuard.Apply(db, list, f.OriginalRowVersion);
            Rules.Require(list.Kind == f.Kind || !list.Items.Any(), "لا يمكن تغيير نوع قائمة بها أسعار؛ أنشئ قائمة جديدة");
        }
        if (f.IsDefault)
            foreach (var other in await db.Set<PriceList>().Where(x => x.Kind == f.Kind && x.IsDefault && x.Id != f.Id).ToListAsync())
                other.IsDefault = false;
        list.Name = f.Name.Trim(); list.Kind = f.Kind; list.IsActive = f.IsActive; list.IsDefault = f.IsDefault; list.ValidFrom = f.ValidFrom; list.ValidTo = f.ValidTo;
        var itemIds = f.Rows.Where(x => !x.Remove).Select(x => x.ItemId).Distinct().ToList();
        var activeItems = await db.Items.Where(x => itemIds.Contains(x.Id) && x.IsActive).Select(x => x.Id).ToListAsync();
        foreach (var row in f.Rows)
        {
            var existing = row.Id == 0 ? null : list.Items.SingleOrDefault(x => x.Id == row.Id && x.IsActive);
            Rules.Require(row.Id == 0 || existing != null, "سطر سعر غير موجود في هذه القائمة. افتح أحدث نسخة.");
            if (row.Remove)
            {
                if (existing != null) existing.IsActive = false; // deactivate, keep history
                continue;
            }
            Rules.Require(activeItems.Contains(row.ItemId), "اختر مادة نشطة لكل سطر");
            Rules.Require(row.PricePerKg >= 0 && row.PricePerKg <= 999999 && decimal.Round(row.PricePerKg, 4) == row.PricePerKg, "سعر الكيلو غير صحيح (حتى 4 منازل)");
            Rules.Require(row.MinQuantityKg >= 0 && row.MinQuantityKg <= 999999999 && decimal.Round(row.MinQuantityKg, 3) == row.MinQuantityKg, "حد الكمية غير صحيح (حتى 3 منازل)");
            if (existing == null)
                list.Items.Add(new PriceListItem { ItemId = row.ItemId, PricePerKg = row.PricePerKg, MinQuantityKg = row.MinQuantityKg });
            else if (existing.ItemId != row.ItemId || existing.MinQuantityKg != row.MinQuantityKg || existing.PricePerKg != row.PricePerKg)
            {
                // A changed tier is a new row; the old row stays (inactive) as the price history used by posted lines.
                existing.IsActive = false;
                list.Items.Add(new PriceListItem { ItemId = row.ItemId, PricePerKg = row.PricePerKg, MinQuantityKg = row.MinQuantityKg });
            }
        }
        var duplicates = list.Items.Where(x => x.IsActive).GroupBy(x => new { x.ItemId, x.MinQuantityKg }).Any(g => g.Count() > 1);
        Rules.Require(!duplicates, "نفس المادة ونفس حد الكمية مكررة في القائمة");
        await db.SaveChangesAsync();
        return list.Id;
    });

    public Task<int> SaveSettings(CommercialSettingsViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(f.MaxLineDiscountPercent is >= 0 and <= 100 && f.MaxDocumentDiscountPercent is >= 0 and <= 100
            && decimal.Round(f.MaxLineDiscountPercent, 2) == f.MaxLineDiscountPercent && decimal.Round(f.MaxDocumentDiscountPercent, 2) == f.MaxDocumentDiscountPercent, "النسبة بين 0 و100 بحد أقصى منزلتين");
        var settings = await db.Set<CommercialSettings>().OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (settings == null) db.Add(settings = new CommercialSettings());
        settings.MaxLineDiscountPercent = f.MaxLineDiscountPercent;
        settings.MaxDocumentDiscountPercent = f.MaxDocumentDiscountPercent;
        await db.SaveChangesAsync();
        return settings.Id;
    });

    public Task<int> SaveTerm(EditPaymentTermViewModel f) => posting.Atomic(async () =>
    {
        Rules.Require(!string.IsNullOrWhiteSpace(f.Name) && f.Name.Trim().Length <= 80, "اسم الشرط مطلوب");
        Rules.Require(f.DaysNet is >= 0 and <= 3650, "عدد الأيام بين 0 و3650");
        Rules.Require(!await db.Set<PaymentTerm>().AnyAsync(x => x.Name == f.Name.Trim() && x.Id != f.Id), "يوجد شرط سداد بنفس الاسم");
        var term = f.Id == 0 ? new PaymentTerm() : await db.Set<PaymentTerm>().SingleOrDefaultAsync(x => x.Id == f.Id) ?? throw new BusinessException("شرط السداد غير موجود");
        // Documents snapshot DaysNet and DueDate, so editing a term never changes posted due dates.
        if (f.Id == 0) db.Add(term);
        term.Name = f.Name.Trim(); term.DaysNet = f.DaysNet; term.IsActive = f.IsActive;
        if (!f.IsActive)
            Rules.Require(await db.Set<PaymentTerm>().AnyAsync(x => x.Id != term.Id && x.IsActive && x.DaysNet == 0) || term.DaysNet != 0 || f.Id == 0,
                "يجب أن يبقى شرط نقدي (0 يوم) نشط واحد على الأقل");
        await db.SaveChangesAsync();
        return term.Id;
    });

    public Task<int> SavePartyTerms(EditPartyTermsViewModel f) => posting.Atomic(async () =>
    {
        var party = await db.Parties.SingleOrDefaultAsync(x => x.Id == f.PartyId) ?? throw new BusinessException("الطرف غير موجود");
        var listKind = party.Kind == PartyKind.Customer ? PriceListKind.Sales : PriceListKind.Purchase;
        Rules.Require(f.DefaultPaymentTermId == null || await db.Set<PaymentTerm>().AnyAsync(x => x.Id == f.DefaultPaymentTermId && x.IsActive), "اختر شرط سداد نشطاً");
        Rules.Require(f.PriceListId == null || await db.Set<PriceList>().AnyAsync(x => x.Id == f.PriceListId && x.Kind == listKind), "قائمة الأسعار لا تناسب نوع الطرف");
        Rules.Require(party.Kind == PartyKind.Customer || f.CreditLimit == null && f.MaxOverdueDays == null, "حد الائتمان وأيام التأخير للعملاء فقط");
        if (f.CreditLimit.HasValue) Rules.Amount(f.CreditLimit.Value);
        Rules.Require(f.MaxOverdueDays is null or (>= 0 and <= 3650), "أيام التأخير بين 0 و3650");
        var terms = await db.Set<PartyCommercialTerms>().SingleOrDefaultAsync(x => x.PartyId == party.Id);
        if (terms == null) db.Add(terms = new PartyCommercialTerms { PartyId = party.Id });
        terms.DefaultPaymentTermId = f.DefaultPaymentTermId; terms.PriceListId = f.PriceListId;
        terms.CreditLimit = f.CreditLimit; terms.MaxOverdueDays = f.MaxOverdueDays;
        await db.SaveChangesAsync();
        return terms.Id;
    });

    // Posted lines whose price differs from the list price that applied at posting (snapshot), newest first.
    public IQueryable<PriceVarianceRow> Variance(DateOnly from, DateOnly to, PriceListKind? kind, bool onlyDifferent) =>
        db.Set<DocumentLineCommercial>().AsNoTracking()
            .Where(x => x.ListUnitPrice != null && x.DocumentLine.Document.Status == DocumentStatus.Finalized && x.DocumentLine.Document.Date >= from && x.DocumentLine.Document.Date <= to
                && (kind == null || (kind == PriceListKind.Sales ? x.DocumentLine.Document.Kind == DocumentKind.Sale : x.DocumentLine.Document.Kind == DocumentKind.Purchase))
                && (!onlyDifferent || x.DocumentLine.UnitPrice != x.ListUnitPrice))
            .OrderByDescending(x => x.DocumentLine.Document.Date).ThenByDescending(x => x.Id)
            .Select(x => new PriceVarianceRow
            {
                DocumentId = x.DocumentLine.DocumentId, Number = x.DocumentLine.Document.Number, Kind = x.DocumentLine.Document.Kind, Date = x.DocumentLine.Document.Date,
                Party = x.DocumentLine.Document.Party!.Name, Item = x.DocumentLine.Item.Name, Quantity = x.DocumentLine.Quantity,
                UnitPrice = x.DocumentLine.UnitPrice, ListUnitPrice = x.ListUnitPrice!.Value, Source = x.PriceSource
            });
}
