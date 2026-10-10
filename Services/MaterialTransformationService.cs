using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Data;
using PlasticFactoryManagement.Models;
using PlasticFactoryManagement.ViewModels;

namespace PlasticFactoryManagement.Services;
public class MaterialTransformationService(ApplicationDbContext db, PostingService posting, InventoryService stock)
{
    internal Task<int> Create(MaterialTransformationRequest f) => posting.Idempotent(f.RequestKey, f.Kind.ToString(), new
    { f.Date, f.Notes, f.Inputs, f.Lines, f.WasteKg, f.WasteReason, f.CostPerKg, f.OtherDirectCost, f.ProductionStageId }, async () =>
    {
        Rules.Require(f.Kind is DocumentKind.Sorting or DocumentKind.Production, "نوع العملية غير صحيح");
        if (f.Kind == DocumentKind.Production)
            Rules.Require(await db.Set<ProductionStage>().AnyAsync(x => x.Id == f.ProductionStageId && x.IsActive), "اختر مرحلة التصنيع");
        Rules.Require(f.Lines.Count > 0 && f.Lines.Count <= 100, "أدخل المخرجات");
        foreach (var line in f.Lines)
            await MaterialValidation.Line(db, line.ItemId, line.Quantity, 0);
        Rules.Require(f.Inputs.Count > 0 && f.Inputs.Select(x => x.BatchId).Distinct().Count() == f.Inputs.Count, "اختر دفعات مختلفة للمدخلات");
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
        var inputs = new List<InventoryBatch>();
        decimal cost = d.DirectCost;
        foreach (var entry in f.Inputs)
        {
            var batch = await db.Batches.SingleOrDefaultAsync(x => x.Id == entry.BatchId);
            Rules.Require(batch != null, "دفعة غير موجودة");
            var c = stock.Consume(batch!, entry.Quantity, d);
            d.Inputs.Add(new TransformationInput { Batch = batch!, Quantity = entry.Quantity, Cost = c });
            inputs.Add(batch!);
            cost += c;
        }

        var costs = Rules.Allocate(cost, f.Lines.Select(x => x.Quantity).ToArray());
        Rules.Require(costs.Sum() == cost, "تكلفة المخرجات لا تساوي تكلفة المدخلات والتشغيل");
        // Stock keeps six-decimal costs. Reconcile cent-level document display separately,
        // assigning its rounding residual to the final submitted output, not back to stock.
        var documentCosts = Rules.Allocate(Rules.Money(cost), f.Lines.Select(x => x.Quantity).ToArray(), 2);
        var originWeights = new Dictionary<int, decimal>();
        for (int i = 0; i < inputs.Count; i++)
        {
            var origins = await db.Set<BatchOrigin>().Where(x => x.BatchId == inputs[i].Id).OrderBy(x => x.SourceBatchId).ToListAsync();
            Rules.Require(origins.Count > 0, "أصل الدفعة مفقود");
            foreach (var o in origins)
                originWeights[o.SourceBatchId] = originWeights.GetValueOrDefault(o.SourceBatchId) + o.Quantity * f.Inputs[i].Quantity / inputs[i].OriginalKg;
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
            var attributed = Rules.Allocate(l.Quantity, f.Inputs.Select(x => x.Quantity).ToArray());
            for (int j = 0; j < inputs.Count; j++)
                db.Add(new BatchLineage { ParentBatch = inputs[j], ChildBatch = child, OutputKgAttributed = attributed[j] });
            var roots = originWeights.OrderBy(x => x.Key).ToArray();
            var weights = Rules.Allocate(l.Quantity, roots.Select(x => x.Value).ToArray());
            for (int j = 0; j < roots.Length; j++)
                db.Add(new BatchOrigin { Batch = child, SourceBatchId = roots[j].Key, Quantity = weights[j] });
        }

        d.Total = Rules.Money(cost);
        await db.SaveChangesAsync();
        return d.Id;
    });
}
