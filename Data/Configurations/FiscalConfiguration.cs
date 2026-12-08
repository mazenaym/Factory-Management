using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;

// TASK-052 fiscal years, periods and their status audit.
public class FiscalYearConfiguration : IEntityTypeConfiguration<FiscalYear>
{
    public void Configure(EntityTypeBuilder<FiscalYear> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(50);
        builder.Property(x => x.ClosedBy).HasMaxLength(256);
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.StartDate).IsUnique();
        builder.HasIndex(x => x.EndDate).IsUnique();
        builder.HasOne(x => x.ClosingEntry).WithMany().HasForeignKey(x => x.ClosingEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_FiscalYear_Dates", "[EndDate]>[StartDate]");
            t.HasCheckConstraint("CK_FiscalYear_Status", "[Status] IN (1,2)");
            t.HasCheckConstraint("CK_FiscalYear_Name", "LEN(LTRIM(RTRIM([Name])))>0");
            t.HasCheckConstraint("CK_FiscalYear_Closed", "([Status]=2 AND [ClosedAt] IS NOT NULL) OR ([Status]=1 AND [ClosingEntryId] IS NULL)");
        });
    }
}

public class FiscalPeriodConfiguration : IEntityTypeConfiguration<FiscalPeriod>
{
    public void Configure(EntityTypeBuilder<FiscalPeriod> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(50);
        builder.Property(x => x.ClosedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.FiscalYearId, x.Number }).IsUnique();
        builder.HasIndex(x => x.StartDate).IsUnique();
        builder.HasIndex(x => x.EndDate).IsUnique();
        builder.HasOne(x => x.FiscalYear).WithMany(x => x.Periods).HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_FiscalPeriod_Dates", "[EndDate]>=[StartDate]");
            t.HasCheckConstraint("CK_FiscalPeriod_Status", "[Status] IN (1,2,3)");
            t.HasCheckConstraint("CK_FiscalPeriod_Number", "[Number] BETWEEN 1 AND 12");
            t.HasCheckConstraint("CK_FiscalPeriod_Closed", "[Status]=1 OR [ClosedAt] IS NOT NULL");
        });
    }
}

public class PeriodStatusLogConfiguration : IEntityTypeConfiguration<PeriodStatusLog>
{
    public void Configure(EntityTypeBuilder<PeriodStatusLog> builder)
    {
        builder.Property(x => x.FromStatus).HasMaxLength(20);
        builder.Property(x => x.ToStatus).HasMaxLength(20);
        builder.Property(x => x.Reason).HasMaxLength(1000);
        builder.HasIndex(x => new { x.FiscalYearId, x.Id });
        builder.HasOne(x => x.FiscalYear).WithMany().HasForeignKey(x => x.FiscalYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.FiscalPeriod).WithMany().HasForeignKey(x => x.FiscalPeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.JournalEntry).WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PeriodStatusLog_Action", "[Action] BETWEEN 1 AND 7");
            // Reopening and unlocking always carry a reason.
            t.HasCheckConstraint("CK_PeriodStatusLog_Reason", "[Action] NOT IN (3,5,7) OR LEN(LTRIM(RTRIM([Reason])))>0");
        });
    }
}
