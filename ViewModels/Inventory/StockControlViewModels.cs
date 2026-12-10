using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace PlasticFactoryManagement.ViewModels.Inventory;
// TASK-053 explicit input and display models for stock counts, manual adjustments and reorder alerts.

public class CreateStockCountViewModel
{
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired]
    public DateOnly Date { get; set; } = BusinessClock.Today;
    public int? ItemId { get; set; }
    [EnumDataType(typeof(MaterialStage))]
    public MaterialStage? Stage { get; set; }
    [StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string Notes { get; set; } = "";
}

public class StockCountLineInput
{
    [Range(1, int.MaxValue)]
    public int LineId { get; set; }
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? CountedKg { get; set; }
    [StringLength(500, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string? Reason { get; set; }
}

public class SaveStockCountViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }
    public List<StockCountLineInput> Lines { get; set; } = [];
}

public class PostStockCountViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
}

public class StockCountListRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public StockCountStatus Status { get; set; }
    public string Scope { get; set; } = "";
    public int Lines { get; set; }
    public int Counted { get; set; }
    public int Differences { get; set; }
}

public class StockCountLineRow
{
    public int LineId { get; set; }
    public int BatchId { get; set; }
    public string BatchNumber { get; set; } = "";
    public string ItemCode { get; set; } = "";
    public string ItemName { get; set; } = "";
    public MaterialStage Stage { get; set; }
    public decimal SystemKg { get; set; }
    public decimal? CountedKg { get; set; }
    public decimal? DifferenceKg { get; set; }
    public string Reason { get; set; } = "";
    public decimal SnapshotUnitCost { get; set; }
    public decimal PostedCost { get; set; }
    // True when the batch moved after the snapshot: the line must be recounted before posting.
    public bool Stale { get; set; }
}

public class StockCountDetailsViewModel
{
    public required StockCount Count { get; init; }
    public List<StockCountLineRow> Lines { get; init; } = [];
    public string? Query { get; init; }
    public int Page { get; init; } = 1;
    public bool HasNext { get; init; }
    public int TotalLines { get; init; }
    public int CountedLines { get; init; }
    public int StaleLines { get; init; }
    public decimal LossKg { get; init; }
    public decimal GainKg { get; init; }
    public decimal LossValue { get; init; }
    public decimal GainValue { get; init; }
    public Guid PostKey { get; init; } = Guid.NewGuid();
}

public class CreateInventoryAdjustmentViewModel
{
    [BindRequired]
    public Guid RequestKey { get; set; } = Guid.NewGuid();
    [BindRequired]
    public DateOnly Date { get; set; } = BusinessClock.Today;
    [BindRequired, Range(1, int.MaxValue, ErrorMessage = "اختر الدفعة")]
    public int BatchId { get; set; }
    // Positive = found / gain, negative = loss.
    [BindRequired, Range(typeof(decimal), "-999999999", "999999999")]
    public decimal Kg { get; set; }
    [BindRequired, EnumDataType(typeof(AdjustmentReason))]
    public AdjustmentReason Reason { get; set; } = AdjustmentReason.Loss;
    [Required(ErrorMessage = "اكتب سبب التسوية"), StringLength(1000, ErrorMessage = "الحد الأقصى لهذا الحقل {1} حرفاً")]
    public string ReasonText { get; set; } = "";
}

public class AdjustmentRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateOnly Date { get; set; }
    public int BatchId { get; set; }
    public string BatchNumber { get; set; } = "";
    public string ItemName { get; set; } = "";
    public decimal Kg { get; set; }
    public decimal Cost { get; set; }
    public AdjustmentReason Reason { get; set; }
    public string ReasonText { get; set; } = "";
    public DocumentStatus Status { get; set; }
    public string CancellationReason { get; set; } = "";
    public int DocumentId { get; set; }
}

public class ShrinkageReasonTotal
{
    public string Label { get; set; } = "";
    public int Count { get; set; }
    public decimal Kg { get; set; }
    public decimal Value { get; set; }
}

public class ShrinkageReportViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public AdjustmentReason? Reason { get; set; }
    public List<ShrinkageReasonTotal> Totals { get; set; } = [];
    public List<AdjustmentRow> Rows { get; set; } = [];
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
}

public class VarianceReportRow
{
    public int CountId { get; set; }
    public string CountNumber { get; set; } = "";
    public DateOnly Date { get; set; }
    public string BatchNumber { get; set; } = "";
    public string ItemName { get; set; } = "";
    public decimal SystemKg { get; set; }
    public decimal CountedKg { get; set; }
    public decimal DifferenceKg { get; set; }
    public decimal Value { get; set; }
    public string Reason { get; set; } = "";
}

public class VarianceReportViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int? ItemId { get; set; }
    public List<Item> Items { get; set; } = [];
    public List<VarianceReportRow> Rows { get; set; } = [];
    public decimal LossKg { get; set; }
    public decimal GainKg { get; set; }
    public decimal LossValue { get; set; }
    public decimal GainValue { get; set; }
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
}

public class LowStockRow
{
    public int ItemId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public MaterialStage Stage { get; set; }
    public decimal CurrentKg { get; set; }
    public decimal MinStockKg { get; set; }
    public decimal? ReorderKg { get; set; }
    public decimal SuggestedKg { get; set; }
    // Admin/Owner only (left empty for Employee).
    public decimal? LastPrice { get; set; }
    public string? LastSupplier { get; set; }
    public DateOnly? LastPurchaseDate { get; set; }
}

public class LowStockViewModel
{
    public string? Query { get; set; }
    public MaterialStage? Stage { get; set; }
    public string? Category { get; set; }
    public List<string> Categories { get; set; } = [];
    public List<LowStockRow> Rows { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
    public bool ShowPurchaseData { get; set; }
}

public class ThresholdRowInput
{
    [Range(1, int.MaxValue)]
    public int ItemId { get; set; }
    [StringLength(24)]
    public string OriginalRowVersion { get; set; } = "";
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? MinStockKg { get; set; }
    [Range(typeof(decimal), "0", "999999999")]
    public decimal? ReorderKg { get; set; }
}

public class ThresholdGridViewModel
{
    public string? Query { get; set; }
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
    public List<ThresholdRowInput> Rows { get; set; } = [];
    // Display-only companions of Rows (same order): never bound on POST.
    public List<(string Code, string Name, MaterialStage Stage, decimal CurrentKg)> Display { get; set; } = [];
}
