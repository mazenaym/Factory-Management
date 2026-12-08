using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;

public class ExpenseClassificationConfiguration : IEntityTypeConfiguration<Expense>, IEntityTypeConfiguration<ExpenseClassificationReview>, IEntityTypeConfiguration<ExpenseDirectCostLink>
{
    public void Configure(EntityTypeBuilder<Expense> b)
    {
        b.HasOne(x => x.PurchaseDocument).WithMany().HasForeignKey(x => x.PurchaseDocumentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InventoryBatch).WithMany().HasForeignKey(x => x.InventoryBatchId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("CK_Expense_Treatment", "([AccountingTreatment] IS NULL AND [AllocationStatus] IS NULL AND [InventoryBatchId] IS NULL) OR "
            + "([AccountingTreatment] IS NOT NULL AND [AllocationStatus] IS NOT NULL AND (([AccountingTreatment]=1 AND [AllocationStatus]=2 AND [DocumentId] IS NOT NULL) OR "
            + "([AccountingTreatment]=2 AND [AllocationStatus]=1 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL) OR "
            + "([AccountingTreatment]=3 AND [AllocationStatus]=0 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL)))"));
    }
    public void Configure(EntityTypeBuilder<ExpenseClassificationReview> b)
    {
        b.HasOne(x => x.Expense).WithOne(x => x.ClassificationReview).HasForeignKey<ExpenseClassificationReview>(x => x.ExpenseId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InventoryBatch).WithMany().HasForeignKey(x => x.InventoryBatchId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("CK_ExpenseReview_Treatment", "LEN(LTRIM(RTRIM([Reason])))>0 AND (([AccountingTreatment]=1 AND [AllocationStatus]=2 AND [DocumentId] IS NOT NULL) OR "
            + "([AccountingTreatment]=2 AND [AllocationStatus]=1 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL) OR "
            + "([AccountingTreatment]=3 AND [AllocationStatus]=0 AND [DocumentId] IS NULL AND [InventoryBatchId] IS NULL))"));
    }
    public void Configure(EntityTypeBuilder<ExpenseDirectCostLink> b)
    {
        b.HasOne(x => x.Expense).WithOne(x => x.DirectCostLink).HasForeignKey<ExpenseDirectCostLink>(x => x.ExpenseId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.CostKey).IsUnique();
        b.ToTable(t => t.HasCheckConstraint("CK_ExpenseCostLink_Key", "LEN(LTRIM(RTRIM([CostKey])))>0"));
    }
}
