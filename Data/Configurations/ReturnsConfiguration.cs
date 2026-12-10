using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
// TASK-055 sales and purchase returns.
public class DocumentReturnConfiguration : IEntityTypeConfiguration<DocumentReturn>
{
    public void Configure(EntityTypeBuilder<DocumentReturn> builder)
    {
        builder.HasIndex(x => x.DocumentId).IsUnique();
        builder.HasIndex(x => x.OriginalDocumentId);
        builder.HasIndex(x => x.RefundTransactionId).IsUnique().HasFilter("[RefundTransactionId] IS NOT NULL");
        builder.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.OriginalDocument).WithMany().HasForeignKey(x => x.OriginalDocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.RefundAmount).HasPrecision(18, 2);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DocumentReturn_Reason", "[Reason] BETWEEN 1 AND 7 AND LEN(LTRIM(RTRIM([ReasonText])))>0");
            t.HasCheckConstraint("CK_DocumentReturn_Refund", "([RefundAmount]=0 AND [RefundCashAccountId] IS NULL AND [RefundTransactionId] IS NULL) OR ([RefundAmount]>0 AND [RefundCashAccountId] IS NOT NULL AND [RefundTransactionId] IS NOT NULL)");
            t.HasCheckConstraint("CK_DocumentReturn_Original", "[OriginalDocumentId]<>[DocumentId]");
        });
    }
}

public class DocumentReturnLineConfiguration : IEntityTypeConfiguration<DocumentReturnLine>
{
    public void Configure(EntityTypeBuilder<DocumentReturnLine> builder)
    {
        builder.HasIndex(x => x.DocumentLineId).IsUnique();
        builder.HasIndex(x => x.OriginalLineId);
        builder.HasOne(x => x.DocumentLine).WithMany().HasForeignKey(x => x.DocumentLineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.OriginalLine).WithMany().HasForeignKey(x => x.OriginalLineId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_DocumentReturnLine_Condition", "[Condition] IN (1,2) AND [Cost]>=0 AND [OriginalLineId]<>[DocumentLineId]"));
    }
}

public class ReturnAllocationConfiguration : IEntityTypeConfiguration<ReturnAllocation>
{
    public void Configure(EntityTypeBuilder<ReturnAllocation> builder)
    {
        builder.HasIndex(x => x.SalesAllocationId);
        builder.HasIndex(x => x.BatchId);
        builder.HasOne(x => x.ReturnLine).WithMany(x => x.Allocations).HasForeignKey(x => x.ReturnLineId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_ReturnAllocation_Quantity", "[Quantity]>0 AND [Cost]>=0"));
    }
}
