using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class MaterialDocumentConfiguration : IEntityTypeConfiguration<MaterialDocument>
{
    public void Configure(EntityTypeBuilder<MaterialDocument> builder)
    {
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => x.RequestKey).IsUnique();
    }
}
