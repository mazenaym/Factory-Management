using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.Property(x => x.Code).HasMaxLength(20);
        builder.Property(x => x.NameAr).HasMaxLength(200);
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.ParentId);
        builder.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Account_Type", "[Type] BETWEEN 1 AND 5");
            t.HasCheckConstraint("CK_Account_Code", "LEN(LTRIM(RTRIM([Code])))>0 AND [Code] NOT LIKE N'%[^0-9]%'");
            t.HasCheckConstraint("CK_Account_Name", "LEN(LTRIM(RTRIM([NameAr])))>0");
        });
    }
}

public class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.Property(x => x.Number).HasMaxLength(30);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.ReversalReason).HasMaxLength(1000);
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => x.Date);
        builder.HasIndex(x => x.RequestKey).IsUnique().HasFilter("[RequestKey] IS NOT NULL");
        builder.HasIndex(x => x.ReversalOfEntryId).IsUnique().HasFilter("[ReversalOfEntryId] IS NOT NULL");
        // One automatic entry per source; reversals are keyed by the original source type.
        builder.HasIndex(x => new { x.SourceType, x.SourceId }).IsUnique().HasFilter("[SourceId] IS NOT NULL AND [SourceType] <> 17").HasDatabaseName("IX_JournalEntry_Source");
        builder.HasIndex(x => new { x.OriginalSourceType, x.SourceId }).IsUnique().HasFilter("[SourceType] = 17 AND [SourceId] IS NOT NULL").HasDatabaseName("IX_JournalEntry_ReversedSource");
        builder.HasOne(x => x.ReversalOf).WithMany().HasForeignKey(x => x.ReversalOfEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_JournalEntry_SourceType", "[SourceType] BETWEEN 1 AND 18");
            t.HasCheckConstraint("CK_JournalEntry_Status", "[Status] IN (1,2)");
            t.HasCheckConstraint("CK_JournalEntry_Reversal", "([SourceType]=17 AND [OriginalSourceType] IS NOT NULL AND [Status]=1) OR ([SourceType]<>17 AND [OriginalSourceType] IS NULL AND [ReversalOfEntryId] IS NULL)");
            t.HasCheckConstraint("CK_JournalEntry_Description", "LEN(LTRIM(RTRIM([Description])))>0");
        });
    }
}

public class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.Property(x => x.Debit).HasPrecision(18, 6);
        builder.Property(x => x.Credit).HasPrecision(18, 6);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => new { x.AccountId, x.JournalEntryId });
        builder.HasIndex(x => x.PartyId);
        builder.HasOne(x => x.JournalEntry).WithMany(x => x.Lines).HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_JournalLine_OneSide", "([Debit]>0 AND [Credit]=0) OR ([Credit]>0 AND [Debit]=0)"));
    }
}

public class ExpenseCategoryAccountConfiguration : IEntityTypeConfiguration<ExpenseCategoryAccount>
{
    public void Configure(EntityTypeBuilder<ExpenseCategoryAccount> builder) => builder.HasIndex(x => x.ExpenseCategoryId).IsUnique();
}

public class AccountingSettingsConfiguration : IEntityTypeConfiguration<AccountingSettings>
{
    public void Configure(EntityTypeBuilder<AccountingSettings> builder)
    {
        builder.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.OpeningEntryId).OnDelete(DeleteBehavior.Restrict);
        foreach (var property in typeof(AccountingSettings).GetProperties().Where(p => p.Name.EndsWith("AccountId") && p.PropertyType == typeof(int)))
            builder.HasOne<Account>().WithMany().HasForeignKey(property.Name).OnDelete(DeleteBehavior.Restrict);
        // Single settings row.
        builder.ToTable(t => t.HasCheckConstraint("CK_AccountingSettings_Single", "[Id]=1"));
    }
}
