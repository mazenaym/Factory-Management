using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;

public class FinancialCorrectionConfiguration : IEntityTypeConfiguration<FinancialCorrection>
{
    public void Configure(EntityTypeBuilder<FinancialCorrection> b)
    {
        b.HasOne(x => x.Expense).WithOne(x => x.Correction).HasForeignKey<FinancialCorrection>(x => x.ExpenseId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.WorkerAdvance).WithOne(x => x.Correction).HasForeignKey<FinancialCorrection>(x => x.WorkerAdvanceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.AssociationPayment).WithOne(x => x.Correction).HasForeignKey<FinancialCorrection>(x => x.AssociationPaymentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ExpenseId).IsUnique().HasFilter("[ExpenseId] IS NOT NULL");
        b.HasIndex(x => x.WorkerAdvanceId).IsUnique().HasFilter("[WorkerAdvanceId] IS NOT NULL");
        b.HasIndex(x => x.AssociationPaymentId).IsUnique().HasFilter("[AssociationPaymentId] IS NOT NULL");
        b.ToTable(t => t.HasCheckConstraint("CK_FinancialCorrection", "[Amount]<0 AND LEN(LTRIM(RTRIM([Reason])))>0 AND "
            + "(CASE WHEN [ExpenseId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [WorkerAdvanceId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [AssociationPaymentId] IS NULL THEN 0 ELSE 1 END)=1"));
    }
}
