using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class DocumentPrintLogConfiguration : IEntityTypeConfiguration<DocumentPrintLog>
{
    public void Configure(EntityTypeBuilder<DocumentPrintLog> builder) => builder.HasIndex(x => new { x.DocumentType, x.DocumentId });
}
