using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class PartyPaymentConfiguration : IEntityTypeConfiguration<PartyPayment>
{
    public void Configure(EntityTypeBuilder<PartyPayment> builder)
    {
        builder.HasIndex(x => x.RequestKey).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_Payment", "[Amount]>0"));
    }
}
