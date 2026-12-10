using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
// TASK-054 commercial terms: payment terms, party terms, document/line discounts, price lists and settings.
public class PaymentTermConfiguration : IEntityTypeConfiguration<PaymentTerm>
{
    public void Configure(EntityTypeBuilder<PaymentTerm> builder)
    {
        builder.HasIndex(x => x.Name).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_PaymentTerm_Days", "[DaysNet] BETWEEN 0 AND 3650 AND LEN(LTRIM(RTRIM([Name])))>0"));
    }
}

public class PartyCommercialTermsConfiguration : IEntityTypeConfiguration<PartyCommercialTerms>
{
    public void Configure(EntityTypeBuilder<PartyCommercialTerms> builder)
    {
        builder.HasIndex(x => x.PartyId).IsUnique();
        builder.Property(x => x.CreditLimit).HasPrecision(18, 2);
        builder.ToTable(t => t.HasCheckConstraint("CK_PartyCommercialTerms_Limits",
            "([CreditLimit] IS NULL OR [CreditLimit]>=0) AND ([MaxOverdueDays] IS NULL OR [MaxOverdueDays] BETWEEN 0 AND 3650)"));
    }
}

public class DocumentCommercialTermsConfiguration : IEntityTypeConfiguration<DocumentCommercialTerms>
{
    public void Configure(EntityTypeBuilder<DocumentCommercialTerms> builder)
    {
        builder.HasIndex(x => x.DocumentId).IsUnique();
        builder.HasIndex(x => x.DueDate);
        foreach (var p in new[] { nameof(DocumentCommercialTerms.GrossTotal), nameof(DocumentCommercialTerms.LineDiscountTotal), nameof(DocumentCommercialTerms.DocumentDiscountAmount), nameof(DocumentCommercialTerms.DiscountTotal) })
            builder.Property(p).HasPrecision(18, 2);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DocumentCommercialTerms_Discount",
                "[GrossTotal]>=0 AND [LineDiscountTotal]>=0 AND [DocumentDiscountAmount]>=0 AND [DiscountTotal]=[LineDiscountTotal]+[DocumentDiscountAmount] AND [DiscountTotal]<=[GrossTotal]");
            t.HasCheckConstraint("CK_DocumentCommercialTerms_Days", "[DaysNet] BETWEEN 0 AND 3650");
            t.HasCheckConstraint("CK_DocumentCommercialTerms_Override", "LEN([CreditOverrideReason])=0 OR LEN(LTRIM(RTRIM([CreditOverrideBy])))>0");
        });
    }
}

public class DocumentLineCommercialConfiguration : IEntityTypeConfiguration<DocumentLineCommercial>
{
    public void Configure(EntityTypeBuilder<DocumentLineCommercial> builder)
    {
        builder.HasIndex(x => x.DocumentLineId).IsUnique();
        builder.HasIndex(x => x.PriceListItemId);
        builder.Property(x => x.GrossTotal).HasPrecision(18, 2);
        builder.Property(x => x.DiscountPercent).HasPrecision(5, 2);
        builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.DocumentDiscountShare).HasPrecision(18, 2);
        builder.Property(x => x.ListUnitPrice).HasPrecision(18, 6);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DocumentLineCommercial_Discount",
                "[GrossTotal]>=0 AND [DiscountAmount]>=0 AND [DocumentDiscountShare]>=0 AND [DiscountAmount]+[DocumentDiscountShare]<=[GrossTotal] AND ([DiscountPercent] IS NULL OR [DiscountPercent] BETWEEN 0 AND 100)");
            t.HasCheckConstraint("CK_DocumentLineCommercial_Source",
                "([PriceSource]=1 AND [PriceListItemId] IS NULL) OR ([PriceSource]=2 AND [PriceListItemId] IS NOT NULL AND [ListUnitPrice] IS NOT NULL)");
        });
    }
}

public class PriceListConfiguration : IEntityTypeConfiguration<PriceList>
{
    public void Configure(EntityTypeBuilder<PriceList> builder)
    {
        builder.HasIndex(x => x.Name).IsUnique();
        // At most one default list per kind.
        builder.HasIndex(x => x.Kind).IsUnique().HasFilter("[IsDefault]=1").HasDatabaseName("IX_PriceList_DefaultPerKind");
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PriceList_Kind", "[Kind] IN (1,2) AND LEN(LTRIM(RTRIM([Name])))>0");
            t.HasCheckConstraint("CK_PriceList_Validity", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidFrom]<=[ValidTo]");
        });
    }
}

public class PriceListItemConfiguration : IEntityTypeConfiguration<PriceListItem>
{
    public void Configure(EntityTypeBuilder<PriceListItem> builder)
    {
        builder.HasIndex(x => new { x.PriceListId, x.ItemId, x.MinQuantityKg }).IsUnique().HasFilter("[IsActive]=1");
        builder.Property(x => x.PricePerKg).HasPrecision(18, 6);
        builder.Property(x => x.MinQuantityKg).HasPrecision(18, 3);
        builder.ToTable(t => t.HasCheckConstraint("CK_PriceListItem_Values", "[PricePerKg]>=0 AND [PricePerKg]<=999999 AND [MinQuantityKg]>=0"));
    }
}

public class CommercialSettingsConfiguration : IEntityTypeConfiguration<CommercialSettings>
{
    public void Configure(EntityTypeBuilder<CommercialSettings> builder)
    {
        builder.Property(x => x.MaxLineDiscountPercent).HasPrecision(5, 2);
        builder.Property(x => x.MaxDocumentDiscountPercent).HasPrecision(5, 2);
        builder.ToTable(t => t.HasCheckConstraint("CK_CommercialSettings_Percent",
            "[MaxLineDiscountPercent] BETWEEN 0 AND 100 AND [MaxDocumentDiscountPercent] BETWEEN 0 AND 100"));
    }
}
