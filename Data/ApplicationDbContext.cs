using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Models;
namespace PlasticFactoryManagement.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IHttpContextAccessor accessor) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Item> Items => Set<Item>(); public DbSet<Party> Parties => Set<Party>(); public DbSet<MaterialDocument> Documents => Set<MaterialDocument>(); public DbSet<InventoryBatch> Batches => Set<InventoryBatch>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<FinancialRequest>().HasKey(x => x.RequestKey);
        b.Entity<FinancialRequest>().Property(x => x.Operation).HasMaxLength(40);
        b.Entity<FinancialRequest>().Property(x => x.PayloadHash).HasMaxLength(64);
        foreach (var type in typeof(AuditedEntity).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(AuditedEntity))))
            b.Entity(type);
        b.HasSequence<long>("DocumentNumbers");
        b.Entity<MaterialDocument>().ToTable("Documents");
        b.Entity<MaterialDocumentLine>().ToTable("DocumentLine");
        b.Entity<InventoryTransaction>().ToTable("InventoryMovement");
        b.Entity<TransformationInput>().ToTable("OperationInput");
        b.Entity<SalesBatchAllocation>().ToTable("SaleAllocation");
        b.Entity<PartyPayment>().ToTable("Payment");
        foreach (var e in b.Model.GetEntityTypes().Where(x => typeof(AuditedEntity).IsAssignableFrom(x.ClrType)))
        {
            foreach (var p in e.GetProperties().Where(p => p.ClrType == typeof(decimal)))
            {
                p.SetPrecision(18);
                p.SetScale(p.Name.Contains("Cost") || p.Name == "UnitPrice" || p.Name == "OutputKgAttributed" ? 6 : p.Name.Contains("Kg") || p.Name == "Quantity" || p.Name.EndsWith("DayFraction") || p.Name.EndsWith("OvertimeHours") ? 3 : 2);
            }
            foreach (var fk in e.GetForeignKeys())
                fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
        b.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        b.Entity<PayrollLine>().Property(x => x.DailyWage).HasPrecision(18, 6);
        b.Entity<Expense>().Navigation(x => x.Correction).AutoInclude();
        b.Entity<WorkerAdvance>().Navigation(x => x.Correction).AutoInclude();
        b.Entity<AssociationPayment>().Navigation(x => x.Correction).AutoInclude();
        b.Entity<Item>().HasIndex(x => x.Code).IsUnique();
        b.Entity<MaterialDocumentLine>().ToTable(t => t.HasCheckConstraint("CK_Line", "[Quantity]>0 AND [UnitPrice]>=0"));
        b.Entity<Attendance>().HasIndex(x => new { x.WorkerId, x.Date }).IsUnique();
        b.Entity<AttendanceCorrection>().HasIndex(x => new { x.AttendanceId, x.Id });
        b.Entity<AttendanceCorrection>().ToTable(t => t.HasCheckConstraint("CK_AttendanceCorrection_Reason", "LEN(LTRIM(RTRIM([Reason])))>0"));
        b.Entity<PayrollAttendanceCorrection>().HasIndex(x => new { x.AttendanceCorrectionId, x.PayrollLineId }).IsUnique();
        b.Entity<PayrollLine>().HasIndex(x => new { x.PayrollId, x.WorkerId }).IsUnique();
        b.Entity<Payroll>().HasIndex(x => new { x.Start, x.End }).IsUnique();
        b.Entity<AssociationInstallment>().HasIndex(x => new { x.SavingAssociationId, x.Period }).IsUnique();
        b.Entity<SavingAssociation>().HasQueryFilter(x => !x.IsDeleted);
        b.Entity<AssociationInstallment>().HasQueryFilter(x => !x.IsDeleted && !x.SavingAssociation.IsDeleted);
        b.Entity<AssociationPayment>().HasQueryFilter(x => !x.AssociationInstallment.IsDeleted && !x.AssociationInstallment.SavingAssociation.IsDeleted);
        b.Entity<LedgerEntry>().HasIndex(x => new { x.PartyId, x.Date });
        b.Entity<InventoryTransaction>().HasIndex(x => new { x.BatchId, x.DocumentId });
        b.Entity<WorkerAdvance>().ToTable(t => t.HasCheckConstraint("CK_Advance", "[Amount]>0 AND [DeductedAmount]>=0 AND [DeductedAmount]<=[Amount]"));
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var user = accessor.HttpContext?.User.Identity?.Name ?? "system";
        foreach (var entry in ChangeTracker.Entries<AuditedEntity>().Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            entry.Entity.UpdatedAt = DateTime.UtcNow;
            entry.Entity.UpdatedBy = user;
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
                entry.Entity.CreatedBy = user;
            }
        }
        return base.SaveChangesAsync(ct);
    }
}
