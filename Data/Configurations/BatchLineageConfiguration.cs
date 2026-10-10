using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class BatchLineageConfiguration : IEntityTypeConfiguration<BatchLineage>
{
    public void Configure(EntityTypeBuilder<BatchLineage> builder)
    {
        builder.HasIndex(x => new { x.ParentBatchId, x.ChildBatchId }).IsUnique();
    }
}
