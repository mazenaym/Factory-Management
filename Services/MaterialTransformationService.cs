using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class MaterialTransformationService(ApplicationDbContext db, PostingService posting, InventoryService stock, JournalPostingService journal, PeriodGuard periods)
{
    internal Task<int> Create(MaterialTransformationRequest f) => posting.Idempotent(f.RequestKey, f.Kind.ToString(), new
    { f.Date, f.Notes, f.Inputs, f.Lines, f.WasteKg, f.WasteReason, f.CostPerKg, f.OtherDirectCost, f.ProductionStageId }, async () =>
    {
        await periods.Require(f.Date); // TASK-052: sorting and production
        Rules.Require(f.Kind is DocumentKind.Sorting or DocumentKind.Production, "نوع العملية غير صحيح");
        if (f.Kind == DocumentKind.Production)
            Rules.Require(await db.Set<ProductionStage>().AnyAsync(x => x.Id == f.ProductionStageId && x.IsActive), "اختر مرحلة التصنيع");
        Rules.Require(f.Lines.Count > 0 && f.Lines.Count <= 100, "أدخل المخرجات");
        foreach (var line in f.Lines)
            await MaterialValidation.Line(db, line.ItemId, line.Quantity, 0);
        Rules.Require(f.Inputs.Count > 0 && f.Inputs.Count <= 100, "أدخل المواد والكميات الداخلة");
        Rules.Require(f.Inputs.All(x => (x.ItemId > 0) != (x.BatchId > 0)), "اختر مادة لكل كمية داخلة");
        Rules.Require(f.Inputs.Select(x => (x.ItemId, x.BatchId)).Distinct().Count() == f.Inputs.Count,
            "المادة مكررة في المدخلات؛ اجمع كمياتها في سطر واحد");
        foreach (var input in f.Inputs)
            Rules.Weight(input.Quantity);
        var inputKg = f.Inputs.Sum(x => x.Quantity);
        var outputKg = f.Lines.Sum(x => x.Quantity);
        Rules.Require(f.WasteKg >= 0 && decimal.Round(f.WasteKg, 3) == f.WasteKg && inputKg == outputKg + f.WasteKg, "المدخلات يجب أن تساوي المخرجات والهالك؛ سجل أي فرق قياس ضمن الهالك مع السبب");
        Rules.Require(f.WasteKg == 0 || !string.IsNullOrWhiteSpace(f.WasteReason), "سبب الهالك مطلوب");
        Rules.Require(f.CostPerKg >= 0 && f.CostPerKg <= 999999999 && decimal.Round(f.CostPerKg, 4) == f.CostPerKg, "تكلفة الكيلو غير صحيحة");
        Rules.Amount(f.OtherDirectCost);
        var newDirectCost = Rules.Money(inputKg * f.CostPerKg + f.OtherDirectCost);
        Rules.Amount(newDirectCost);
        var d = new MaterialDocument
        {
            Kind = f.Kind,
            RequestKey = f.RequestKey,
            Date = f.Date,
            Number = await posting.Number(f.Kind == DocumentKind.Sorting ? "SRT" : "PRD", f.Date),
            ProductionStageId = f.Kind == DocumentKind.Production ? f.ProductionStageId : null,
            InputKg = inputKg,
            OutputKg = outputKg,
            WasteKg = f.WasteKg,
            WasteReason = f.WasteReason,
            Notes = f.Notes,
            CostPerKg = f.CostPerKg,
            DirectCost = newDirectCost
        };
        db.Add(d);
        var consumed = new List<InventoryService.Consumption>();
        foreach (var entry in f.Inputs)
        {
            if (entry.ItemId > 0)
                consumed.AddRange(await stock.ConsumeItem(entry.ItemId, entry.Quantity, d));
            else
            {
                // Compatibility for internal historical test/replay callers; not bound by MVC.
                var batch = await db.Batches.SingleOrDefaultAsync(x => x.Id == entry.BatchId);
                Rules.Require(batch != null, "مصدر المخزون غير موجود");
                consumed.Add(new(batch!, entry.Quantity, stock.Consume(batch!, entry.Quantity, d)));
            }
        }
        foreach (var input in consumed)
            d.Inputs.Add(new TransformationInput { Batch = input.Batch, Quantity = input.Quantity, Cost = input.Cost });
        var cost = d.DirectCost + consumed.Sum(x => x.Cost);

        var costs = Rules.Allocate(cost, f.Lines.Select(x => x.Quantity).ToArray());
        Rules.Require(costs.Sum() == cost, "تكلفة المخرجات لا تساوي تكلفة المدخلات والتشغيل");
        // Stock keeps six-decimal costs. Reconcile cent-level document display separately,
        // assigning its rounding residual to the final submitted output, not back to stock.
        var documentCosts = Rules.Allocate(Rules.Money(cost), f.Lines.Select(x => x.Quantity).ToArray(), 2);
        var originWeights = new Dictionary<int, decimal>();
        for (int i = 0; i < consumed.Count; i++)
        {
            var origins = await db.Set<BatchOrigin>().Where(x => x.BatchId == consumed[i].Batch.Id).OrderBy(x => x.SourceBatchId).ToListAsync();
            Rules.Require(origins.Count > 0, "أصل الدفعة مفقود");
            foreach (var o in origins)
                originWeights[o.SourceBatchId] = originWeights.GetValueOrDefault(o.SourceBatchId) + o.Quantity * consumed[i].Quantity / consumed[i].Batch.OriginalKg;
        }

        for (int i = 0; i < f.Lines.Count; i++)
        {
            var l = f.Lines[i];
            var line = new MaterialDocumentLine
            {
                Document = d,
                ItemId = l.ItemId,
                Quantity = l.Quantity,
                Total = documentCosts[i]
            };
            d.Lines.Add(line);
            var child = await stock.Receive(d, line, costs[i]);
            var attributed = Rules.Allocate(l.Quantity, consumed.Select(x => x.Quantity).ToArray());
            for (int j = 0; j < consumed.Count; j++)
                db.Add(new BatchLineage { ParentBatch = consumed[j].Batch, ChildBatch = child, OutputKgAttributed = attributed[j] });
            var roots = originWeights.OrderBy(x => x.Key).ToArray();
            var weights = Rules.Allocate(l.Quantity, roots.Select(x => x.Value).ToArray());
            for (int j = 0; j < roots.Length; j++)
                db.Add(new BatchOrigin { Batch = child, SourceBatchId = roots[j].Key, Quantity = weights[j] });
        }

        d.Total = Rules.Money(cost);
        await db.SaveChangesAsync();
        await journal.PostDocument(d);
        return d.Id;
    });
}
