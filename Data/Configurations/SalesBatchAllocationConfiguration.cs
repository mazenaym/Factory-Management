using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;

public class SalesBatchAllocationConfiguration : IEntityTypeConfiguration<SalesBatchAllocation>
{
    public void Configure(EntityTypeBuilder<SalesBatchAllocation> builder)
    {
        // A small output after material loss can have a unit cost larger than its
        // total batch cost. Preserve the full range of Cost(18,6) / KG(18,3).
        builder.Property(x => x.UnitCost).HasPrecision(21, 6);
    }
}
