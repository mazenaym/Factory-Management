using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace PlasticFactoryManagement.Data.Configurations;
// TASK-056 quotations, sales orders and purchase orders (one TPH table "Orders", discriminator column Kind).
public class OrderHeaderConfiguration : IEntityTypeConfiguration<OrderHeader>
{
    public void Configure(EntityTypeBuilder<OrderHeader> builder)
    {
        builder.ToTable("Orders", t =>
        {
            t.HasCheckConstraint("CK_Order_Status", "([Kind]=1 AND [Status] BETWEEN 1 AND 6) OR ([Kind] IN (2,3) AND [Status] IN (1,7,8,9,10,11))");
            t.HasCheckConstraint("CK_Order_Totals", "[GrossTotal]>=0 AND [DocumentDiscountAmount]>=0 AND [Total]>=0 AND [Total]=[GrossTotal]-[DocumentDiscountAmount]-[LineDiscountTotal]");
            t.HasCheckConstraint("CK_Order_Dates", "([ValidUntil] IS NULL OR [ValidUntil]>=[Date]) AND ([ExpectedDate] IS NULL OR [ExpectedDate]>=[Date])");
            t.HasCheckConstraint("CK_Order_Reason", "[Status] NOT IN (4,10) OR LEN(LTRIM(RTRIM([CloseReason])))>0");
        });
        builder.HasDiscriminator<OrderKind>("Kind")
            .HasValue<Quotation>(OrderKind.Quotation).HasValue<SalesOrder>(OrderKind.SalesOrder).HasValue<PurchaseOrder>(OrderKind.PurchaseOrder);
        builder.HasIndex(x => x.Number).IsUnique();
        builder.HasIndex(x => x.RequestKey).IsUnique();
        builder.HasIndex(x => new { x.Status, x.ExpectedDate });
        builder.HasIndex(x => new { x.PartyId, x.Date });
        builder.Property(x => x.GrossTotal).HasPrecision(18, 2);
        builder.Property(x => x.LineDiscountTotal).HasPrecision(18, 2);
        builder.Property(x => x.DocumentDiscountAmount).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);
    }
}

public class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
{
    public void Configure(EntityTypeBuilder<Quotation> builder)
    {
        builder.HasOne(x => x.ConvertedSalesOrder).WithMany().HasForeignKey(x => x.ConvertedSalesOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ConvertedSalesOrderId).IsUnique().HasFilter("[ConvertedSalesOrderId] IS NOT NULL");
    }
}

public class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> builder)
    {
        builder.HasOne(x => x.Quotation).WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Restrict);
        // A quotation converts at most once.
        builder.HasIndex(x => x.QuotationId).IsUnique().HasFilter("[QuotationId] IS NOT NULL");
    }
}

public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines", t => t.HasCheckConstraint("CK_OrderLine_Values",
            "[OrderedKg]>0 AND [UnitPrice]>=0 AND [DiscountAmount]>=0 AND [DocumentDiscountShare]>=0 AND [Total]>=0 AND ([DiscountPercent] IS NULL OR [DiscountPercent] BETWEEN 0 AND 100)"));
        builder.HasOne(x => x.Order).WithMany(x => x.Lines).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.ItemId);
        builder.Property(x => x.DiscountPercent).HasPrecision(5, 2);
    }
}

public class OrderChangeLogConfiguration : IEntityTypeConfiguration<OrderChangeLog>
{
    public void Configure(EntityTypeBuilder<OrderChangeLog> builder)
    {
        builder.HasIndex(x => new { x.OrderId, x.Id });
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.OrderLine).WithMany().HasForeignKey(x => x.OrderLineId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_OrderChangeLog_Action", "LEN(LTRIM(RTRIM([Action])))>0"));
    }
}

public class DocumentLineOrderLinkConfiguration : IEntityTypeConfiguration<DocumentLineOrderLink>
{
    public void Configure(EntityTypeBuilder<DocumentLineOrderLink> builder)
    {
        builder.HasIndex(x => x.DocumentLineId).IsUnique();
        builder.HasIndex(x => x.SalesOrderLineId).HasFilter("[SalesOrderLineId] IS NOT NULL");
        builder.HasIndex(x => x.PurchaseOrderLineId).HasFilter("[PurchaseOrderLineId] IS NOT NULL");
        builder.HasOne(x => x.DocumentLine).WithMany().HasForeignKey(x => x.DocumentLineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SalesOrderLine).WithMany().HasForeignKey(x => x.SalesOrderLineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PurchaseOrderLine).WithMany().HasForeignKey(x => x.PurchaseOrderLineId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_DocumentLineOrderLink_One", "([SalesOrderLineId] IS NULL AND [PurchaseOrderLineId] IS NOT NULL) OR ([SalesOrderLineId] IS NOT NULL AND [PurchaseOrderLineId] IS NULL)"));
    }
}

public class OrderSettingsConfiguration : IEntityTypeConfiguration<OrderSettings>
{
    public void Configure(EntityTypeBuilder<OrderSettings> builder)
    {
        builder.Property(x => x.OverDeliveryTolerancePercent).HasPrecision(5, 2);
        builder.ToTable(t => t.HasCheckConstraint("CK_OrderSettings_Tolerance", "[OverDeliveryTolerancePercent] BETWEEN 0 AND 100"));
    }
}
