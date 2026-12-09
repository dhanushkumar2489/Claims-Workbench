using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClaimsWorkbench.Api.Data;

/// <summary>
/// EF Core context mapped onto the schema created by database/02_create_tables.sql.
///
/// The SQL scripts own the schema. This app never creates or migrates the database:
/// there are no migrations and no EnsureCreated() call. If you change a table, change the script first,
/// then update the mapping here to match.
///
/// EF Core is used directly from the services. DbContext already acts as the unit of work and
/// DbSet as the repository, so there is no extra repository layer.
/// </summary>
public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claimant> Claimants => Set<Claimant>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimEvent> ClaimEvents => Set<ClaimEvent>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();
    public DbSet<Communication> Communications => Set<Communication>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enums are stored by name (NVARCHAR) to match the CHECK constraints in the scripts.
        configurationBuilder.Properties<ClaimStatus>().HaveConversion<string>();
        configurationBuilder.Properties<ClaimType>().HaveConversion<string>();
        configurationBuilder.Properties<LiabilityDecision>().HaveConversion<string>();
        configurationBuilder.Properties<ClaimEventType>().HaveConversion<string>();
        configurationBuilder.Properties<CommunicationDirection>().HaveConversion<string>();
        configurationBuilder.Properties<RecipientType>().HaveConversion<string>();

        // Money: DECIMAL(18,2). Timestamps: DATETIME2(0), always UTC.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<DateTime>().HavePrecision(0).HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claimant>(e =>
        {
            e.ToTable("Claimants");
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.AddressLine).HasMaxLength(200);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Country).HasMaxLength(100);
        });

        modelBuilder.Entity<Policy>(e =>
        {
            e.ToTable("Policies");
            e.HasIndex(x => x.PolicyNumber).IsUnique();
            e.Property(x => x.PolicyNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.Market).HasMaxLength(50).IsRequired();
            e.Property(x => x.ProductType).HasMaxLength(20);
            e.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsUnicode(false);

            // FK has no ON DELETE CASCADE in the script, so EF must not assume one.
            e.HasOne(x => x.Claimant).WithMany(c => c.Policies)
             .HasForeignKey(x => x.ClaimantId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Claim>(e =>
        {
            e.ToTable("Claims");
            e.HasIndex(x => x.ClaimNumber).IsUnique();
            e.Property(x => x.ClaimNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.ClaimType).HasMaxLength(20);
            e.Property(x => x.Status).HasMaxLength(30);
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.IncidentLocation).HasMaxLength(200);
            e.Property(x => x.AssignedAdjuster).HasMaxLength(100);
            e.Property(x => x.LiabilityDecision).HasMaxLength(20);
            e.Property(x => x.LiabilityNotes).HasMaxLength(1000);

            e.Property(x => x.Version).IsConcurrencyToken();

            e.HasOne(x => x.Policy).WithMany(p => p.Claims)
             .HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClaimEvent>(e =>
        {
            e.ToTable("ClaimEvents");
            e.Property(x => x.EventType).HasMaxLength(30);
            e.Property(x => x.FromStatus).HasMaxLength(30);
            e.Property(x => x.ToStatus).HasMaxLength(30);
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.Property(x => x.PerformedBy).HasMaxLength(100).IsRequired();

            e.HasOne(x => x.Claim).WithMany(c => c.Events)
             .HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClaimDocument>(e =>
        {
            e.ToTable("ClaimDocuments");
            e.HasIndex(x => x.StoredFileName).IsUnique();
            e.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.StoredFileName).HasMaxLength(100).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            e.Property(x => x.UploadedBy).HasMaxLength(100).IsRequired();

            e.HasOne(x => x.Claim).WithMany(c => c.Documents)
             .HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Communication>(e =>
        {
            e.ToTable("Communications");
            e.Property(x => x.Direction).HasMaxLength(10);
            e.Property(x => x.RecipientType).HasMaxLength(20);
            e.Property(x => x.Recipient).HasMaxLength(150).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            e.Property(x => x.SentBy).HasMaxLength(100).IsRequired();

            e.HasOne(x => x.Claim).WithMany(c => c.Communications)
             .HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    /// <summary>
    /// SQL Server DATETIME2 has no time zone, so values come back as DateTimeKind.Unspecified.
    /// All values are stored in UTC, so this marks them as UTC on read. The JSON output then
    /// carries a "Z" suffix and Angular shows the correct local time.
    /// </summary>
    internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
