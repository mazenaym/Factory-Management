using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class InventoryBatchConfiguration : IEntityTypeConfiguration<InventoryBatch>
{
    public void Configure(EntityTypeBuilder<InventoryBatch> builder)
    {
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => new { x.ItemId, x.Date });
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Batch_Quantity", "[AvailableKg]>=0 AND [AvailableKg]<=[OriginalKg]");
            t.HasCheckConstraint("CK_Batch_Cost", "[RemainingCost]>=0");
        });
    }
}
