using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
// TASK-053 stock counts, manual adjustments and item reorder thresholds.
public class StockCountConfiguration : IEntityTypeConfiguration<StockCount>
{
    public void Configure(EntityTypeBuilder<StockCount> builder)
    {
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => x.RequestKey).IsUnique();
        builder.HasIndex(x => x.DocumentId).IsUnique().HasFilter("[DocumentId] IS NOT NULL");
        builder.HasIndex(x => new { x.Status, x.Date });
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_StockCount_Status", "[Status] IN (1,2,3)");
            t.HasCheckConstraint("CK_StockCount_Document", "([Status]=1 AND [DocumentId] IS NULL) OR ([Status] IN (2,3) AND [DocumentId] IS NOT NULL)");
            t.HasCheckConstraint("CK_StockCount_Cancellation", "[Status]<>3 OR LEN(LTRIM(RTRIM([CancellationReason])))>0");
        });
    }
}

public class StockCountLineConfiguration : IEntityTypeConfiguration<StockCountLine>
{
    public void Configure(EntityTypeBuilder<StockCountLine> builder)
    {
        builder.HasIndex(x => new { x.StockCountId, x.BatchId }).IsUnique();
        builder.HasIndex(x => x.BatchId);
        builder.Property(x => x.CountedKg).HasPrecision(18, 3);
        builder.Property(x => x.DifferenceKg).HasPrecision(18, 3).HasComputedColumnSql("[CountedKg]-[SystemKg]", stored: true);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_StockCountLine_System", "[SystemKg]>=0 AND [SnapshotUnitCost]>=0");
            t.HasCheckConstraint("CK_StockCountLine_Counted", "[CountedKg] IS NULL OR [CountedKg]>=0");
        });
    }
}

public class InventoryAdjustmentConfiguration : IEntityTypeConfiguration<InventoryAdjustment>
{
    public void Configure(EntityTypeBuilder<InventoryAdjustment> builder)
    {
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => x.RequestKey).IsUnique();
        builder.HasIndex(x => x.DocumentId).IsUnique();
        builder.HasIndex(x => new { x.Date, x.Reason });
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_InventoryAdjustment_Kg", "[Kg]<>0");
            t.HasCheckConstraint("CK_InventoryAdjustment_Reason", "[Reason] BETWEEN 1 AND 7 AND LEN(LTRIM(RTRIM([ReasonText])))>0");
            t.HasCheckConstraint("CK_InventoryAdjustment_Status", "[Status]<>1 OR LEN(LTRIM(RTRIM([CancellationReason])))>0");
        });
    }
}

public class ItemStockLevelConfiguration : IEntityTypeConfiguration<ItemStockLevel>
{
    public void Configure(EntityTypeBuilder<ItemStockLevel> builder)
    {
        builder.HasIndex(x => x.ItemId).IsUnique();
        builder.Property(x => x.MinStockKg).HasPrecision(18, 3);
        builder.Property(x => x.ReorderKg).HasPrecision(18, 3);
        builder.ToTable(t => t.HasCheckConstraint("CK_ItemStockLevel_Thresholds",
            "([MinStockKg] IS NULL OR [MinStockKg]>=0) AND ([ReorderKg] IS NULL OR [ReorderKg]>=0) AND ([MinStockKg] IS NULL OR [ReorderKg] IS NULL OR [MinStockKg]<=[ReorderKg]) AND ([ReorderKg] IS NULL OR [MinStockKg] IS NOT NULL)"));
    }
}
