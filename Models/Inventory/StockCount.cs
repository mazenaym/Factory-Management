using System.ComponentModel.DataAnnotations;

namespace PlasticFactoryManagement.Models.Inventory;
// TASK-053: physical stock take. Draft lines are editable; posting creates one MaterialDocument (Kind StockCount, same number)
// whose InventoryTransactions carry every non-zero difference. Cancellation reverses into the same document.
public class StockCount : AuditedEntity
{
    [MaxLength(50)]
    public string Number { get; set; } = "";
    public Guid RequestKey { get; set; }
    public DateOnly Date { get; set; }
    public StockCountStatus Status { get; set; } = StockCountStatus.Draft;
    [MaxLength(1000)]
    public string Notes { get; set; } = "";
    // Scope chosen at creation (null = whole stock).
    public int? ItemId { get; set; }
    public Item? Item { get; set; }
    public MaterialStage? Stage { get; set; }
    public int? DocumentId { get; set; }
    public MaterialDocument? Document { get; set; }
    public DateTime? PostedAt { get; set; }
    [MaxLength(1000)]
    public string CancellationReason { get; set; } = "";
    public List<StockCountLine> Lines { get; set; } = [];
}

public class StockCountLine : AuditedEntity
{
    public int StockCountId { get; set; }
    public StockCount StockCount { get; set; } = null!;
    public int BatchId { get; set; }
    public InventoryBatch Batch { get; set; } = null!;
    // Snapshot at creation (or at the last recount of the line).
    public decimal SystemKg { get; set; }
    public decimal SnapshotUnitCost { get; set; }
    // Highest InventoryMovement id of the batch at snapshot time: any later movement forces a recount.
    public int SnapshotMovementId { get; set; }
    public decimal? CountedKg { get; set; }
    // Persisted computed column: CountedKg - SystemKg (null until counted).
    public decimal? DifferenceKg { get; set; }
    [MaxLength(500)]
    public string Reason { get; set; } = "";
    // Signed cost booked at posting (0 for zero differences).
    public decimal PostedCost { get; set; }
}
