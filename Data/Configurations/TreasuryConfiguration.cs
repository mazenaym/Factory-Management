using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
public class CashAccountConfiguration : IEntityTypeConfiguration<CashAccount>
{
    public void Configure(EntityTypeBuilder<CashAccount> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(150);
        builder.Property(x => x.BankName).HasMaxLength(150);
        builder.Property(x => x.AccountReference).HasMaxLength(50);
        builder.Property(x => x.ProviderName).HasMaxLength(150);
        // Nullable decimals are skipped by the global precision rule.
        foreach (var money in new[] { nameof(CashAccount.DailyLimit), nameof(CashAccount.MonthlyLimit), nameof(CashAccount.FeePercent), nameof(CashAccount.FixedFee) })
            builder.Property(money).HasPrecision(18, 2);
        builder.Ignore(x => x.IsDefault);
        builder.Ignore(x => x.SupportsFee);
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.IsDefaultForCash).IsUnique().HasFilter("[IsDefaultForCash] = 1");
        builder.HasIndex(x => x.IsDefaultForBank).IsUnique().HasFilter("[IsDefaultForBank] = 1");
        builder.HasIndex(x => x.IsDefaultForVodafoneCash).IsUnique().HasFilter("[IsDefaultForVodafoneCash] = 1");
        builder.HasIndex(x => x.IsDefaultForInstaPay).IsUnique().HasFilter("[IsDefaultForInstaPay] = 1");
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_CashAccount_Type", "[Type] IN (1,2,3,4)");
            t.HasCheckConstraint("CK_CashAccount_Defaults", "([IsDefaultForCash]=0 OR [Type]=1) AND ([IsDefaultForBank]=0 OR [Type]=2) AND ([IsDefaultForVodafoneCash]=0 OR [Type]=3) AND ([IsDefaultForInstaPay]=0 OR [Type]=4)");
            t.HasCheckConstraint("CK_CashAccount_Fees", "([FeePercent] IS NULL OR ([FeePercent]>=0 AND [FeePercent]<=100)) AND ([FixedFee] IS NULL OR [FixedFee]>=0) AND ([DailyLimit] IS NULL OR [DailyLimit]>0) AND ([MonthlyLimit] IS NULL OR [MonthlyLimit]>0) AND ([Type]<>1 OR ([FeePercent] IS NULL AND [FixedFee] IS NULL))");
            t.HasCheckConstraint("CK_CashAccount_Name", "LEN(LTRIM(RTRIM([Name])))>0");
        });
    }
}

public class CashTransactionConfiguration : IEntityTypeConfiguration<CashTransaction>
{
    public void Configure(EntityTypeBuilder<CashTransaction> builder)
    {
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasOne(x => x.ReversalOf).WithMany().HasForeignKey(x => x.ReversalOfTransactionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.CashAccountId, x.Date });
        builder.HasIndex(x => x.ReversalOfTransactionId).IsUnique().HasFilter("[ReversalOfTransactionId] IS NOT NULL");
        builder.HasOne(x => x.ParentTransaction).WithMany().HasForeignKey(x => x.ParentTransactionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ParentTransactionId).HasFilter("[ParentTransactionId] IS NOT NULL");
        builder.HasIndex(x => new { x.Date, x.Id });
        builder.HasIndex(x => x.ReconciliationId);
        builder.HasIndex(x => x.PaymentId);
        builder.HasIndex(x => x.ExpenseId);
        builder.HasIndex(x => x.PayrollId);
        builder.HasIndex(x => x.WorkerAdvanceId);
        builder.HasIndex(x => x.TransferId);
        builder.HasIndex(x => x.ChequeId);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_CashTransaction_Amount", "[Amount]<>0");
            t.HasCheckConstraint("CK_CashTransaction_Kind", "[Kind] BETWEEN 1 AND 13");
            t.HasCheckConstraint("CK_CashTransaction_Fee", "([Kind]=13 AND [ParentTransactionId] IS NOT NULL AND [Amount]<0) OR ([Kind]<>13 AND [ParentTransactionId] IS NULL)");
            t.HasCheckConstraint("CK_CashTransaction_Reversal", "([Kind]=10 AND [ReversalOfTransactionId] IS NOT NULL) OR ([Kind]<>10 AND [ReversalOfTransactionId] IS NULL)");
        });
    }
}

public class CashTransferConfiguration : IEntityTypeConfiguration<CashTransfer>
{
    public void Configure(EntityTypeBuilder<CashTransfer> builder)
    {
        builder.Property(x => x.Number).HasMaxLength(30);
        builder.Property(x => x.Reference).HasMaxLength(200);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.CancellationReason).HasMaxLength(1000);
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => x.RequestKey).IsUnique();
        builder.HasOne(x => x.FromAccount).WithMany().HasForeignKey(x => x.FromAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ToAccount).WithMany().HasForeignKey(x => x.ToAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_CashTransfer_Amount", "[Amount]>0");
            t.HasCheckConstraint("CK_CashTransfer_Accounts", "[FromAccountId]<>[ToAccountId]");
        });
    }
}

public class BankReconciliationConfiguration : IEntityTypeConfiguration<BankReconciliation>
{
    public void Configure(EntityTypeBuilder<BankReconciliation> builder)
    {
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.DifferenceReason).HasMaxLength(1000);
        builder.Property(x => x.FinalizedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.CashAccountId, x.StatementDate });
        // At most one open draft per bank account.
        builder.HasIndex(x => x.CashAccountId).IsUnique().HasFilter("[Status] = 1").HasDatabaseName("IX_BankReconciliation_OneDraft");
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_BankReconciliation_Status", "[Status] IN (1,2)");
            t.HasCheckConstraint("CK_BankReconciliation_Final", "[Status]=1 OR [FinalDifference]=0 OR LEN(LTRIM(RTRIM([DifferenceReason])))>0");
        });
    }
}
