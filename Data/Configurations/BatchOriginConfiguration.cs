using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class BatchOriginConfiguration : IEntityTypeConfiguration<BatchOrigin>
{
    public void Configure(EntityTypeBuilder<BatchOrigin> builder)
    {
        builder.HasIndex(x => new { x.BatchId, x.SourceBatchId }).IsUnique();
        builder.Property(x => x.Quantity).HasPrecision(18, 6);
    }
}
