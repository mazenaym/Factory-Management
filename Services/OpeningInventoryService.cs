using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.ViewModels.Inventory;

namespace PlasticFactoryManagement.Services;

public class OpeningInventoryService(ApplicationDbContext db, PostingService posting, InventoryService stock, JournalPostingService journal, PeriodGuard periods)
{
    public Task<int> Create(CreateOpeningInventoryViewModel input) => posting.Idempotent(input.RequestKey, "OpeningInventory", new
    {
        input.ItemId, input.Stage,
        Quantity = input.Quantity.ToString("G29", System.Globalization.CultureInfo.InvariantCulture),
        HistoricalCost = input.HistoricalCost.ToString("G29", System.Globalization.CultureInfo.InvariantCulture),
        input.Date, input.Notes
    }, async () =>
    {
        Rules.Weight(input.Quantity);
        Rules.Amount(input.HistoricalCost);
        Rules.Require(input.Date != default, "تاريخ الرصيد الافتتاحي مطلوب");
        await periods.Require(input.Date); // TASK-052 (earlier dates are checked at the cutover date)
        Rules.Require((input.Notes?.Length ?? 0) <= 2000, "المرجع / الملاحظات بحد أقصى 2000 حرف");
        var item = await db.Items.SingleOrDefaultAsync(x => x.Id == input.ItemId && x.IsActive);
        Rules.Require(item != null, "اختر مادة نشطة");
        Rules.Require(Enum.IsDefined(input.Stage) && item!.Stage == input.Stage,
            "المرحلة يجب أن تطابق مرحلة المادة؛ اختر مادة أخرى للمرحلة المطلوبة");

        var document = new MaterialDocument
        {
            Kind = DocumentKind.OpeningBalance,
            Status = DocumentStatus.Finalized,
            RequestKey = input.RequestKey,
            Number = await posting.Number("OPN", input.Date),
            Date = input.Date,
            InputKg = input.Quantity,
            Total = input.HistoricalCost,
            Notes = input.Notes ?? ""
        };
        var line = new MaterialDocumentLine
        {
            Document = document,
            ItemId = item!.Id,
            Quantity = input.Quantity,
            // The supplied total is authoritative; unit cost is a derived six-decimal display value.
            UnitPrice = decimal.Round(input.HistoricalCost / input.Quantity, 6, MidpointRounding.ToZero),
            Total = input.HistoricalCost
        };
        document.Lines.Add(line);
        db.Add(document);
        var batch = await stock.Receive(document, line, input.HistoricalCost, "OBL");
        db.Add(new BatchOrigin { Batch = batch, SourceBatch = batch, Quantity = batch.OriginalKg });
        await journal.PostDocument(document);
        return document.Id;
    });
}
