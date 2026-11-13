using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Data;

public class AkkDbContext : DbContext
{
    public AkkDbContext(DbContextOptions<AkkDbContext> options) : base(options)
    {
    }

    public DbSet<CookieCutter> CookieCutters => Set<CookieCutter>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<Tote> Totes => Set<Tote>();
    public DbSet<CookieCutterSet> CookieCutterSets => Set<CookieCutterSet>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<CookieCutterTag> CookieCutterTags => Set<CookieCutterTag>();
    public DbSet<CookieCutterDuplicate> CookieCutterDuplicates => Set<CookieCutterDuplicate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CookieCutter>(entity =>
        {
            entity.HasKey(e => e.CookieCutterId);

            // The database has triggers on this table (UpdatedAt maintenance, and
            // cleanup of duplicate pairs on delete). EF must be told so it avoids
            // OUTPUT clauses that SQL Server rejects on tables with triggers.
            entity.ToTable(t =>
            {
                t.HasTrigger("TR_CookieCutters_UpdateTimestamp");
                t.HasTrigger("TR_CookieCutters_Delete");
            });

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .ValueGeneratedOnAddOrUpdate();

            // Persisted computed column: the longer of length and width.
            entity.Property(e => e.MaxDimensionInches)
                .HasComputedColumnSql(
                    "CASE WHEN [LengthInches] IS NULL THEN [WidthInches] " +
                    "WHEN [WidthInches] IS NULL THEN [LengthInches] " +
                    "WHEN [LengthInches] >= [WidthInches] THEN [LengthInches] " +
                    "ELSE [WidthInches] END",
                    stored: true);

            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.MaxDimensionInches);

            // No cascading actions: the database refuses to delete a material or tote
            // that is in use, and a trigger ungroups cutters when a set is deleted.
            entity.HasOne(e => e.Material).WithMany()
                .HasForeignKey(e => e.MaterialId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.Tote).WithMany()
                .HasForeignKey(e => e.ToteId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.Set).WithMany()
                .HasForeignKey(e => e.SetId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Material>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Tote>(entity =>
        {
            entity.HasIndex(e => e.Label).IsUnique();
        });

        modelBuilder.Entity<CookieCutterSet>(entity =>
        {
            entity.ToTable(t => t.HasTrigger("TR_CookieCutterSets_Delete"));
            entity.HasIndex(e => e.Name);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<CookieCutterTag>(entity =>
        {
            entity.HasKey(e => new { e.CookieCutterId, e.TagId });

            entity.HasOne(e => e.CookieCutter).WithMany(c => c.CookieCutterTags)
                .HasForeignKey(e => e.CookieCutterId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tag).WithMany()
                .HasForeignKey(e => e.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CookieCutterDuplicate>(entity =>
        {
            entity.HasKey(e => new { e.CookieCutterIdA, e.CookieCutterIdB });

            // Rows are removed by the TR_CookieCutters_Delete trigger.
            entity.HasOne(e => e.CookieCutterA).WithMany()
                .HasForeignKey(e => e.CookieCutterIdA)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.CookieCutterB).WithMany()
                .HasForeignKey(e => e.CookieCutterIdB)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
