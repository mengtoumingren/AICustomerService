using KnowledgeBase.Host.Domain.Entities;
using KnowledgeBase.Host.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeBase.Host.Infrastructure.Data;

public class KnowledgeBaseDbContext : DbContext
{
    public KnowledgeBaseDbContext(DbContextOptions<KnowledgeBaseDbContext> options)
        : base(options)
    {
    }

    public DbSet<KnowledgeCategory> KnowledgeCategories => Set<KnowledgeCategory>();

    public DbSet<KnowledgeEntry> KnowledgeEntries => Set<KnowledgeEntry>();

    public DbSet<KnowledgeEntryTag> KnowledgeEntryTags => Set<KnowledgeEntryTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<KnowledgeCategory>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.AppId, x.Code }).IsUnique();
            entity.HasIndex(x => new { x.AppId, x.HierarchyCode });
            entity.Property(x => x.AppId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.HierarchyCode).HasMaxLength(500).IsRequired();
            entity.Property(x => x.ParentHierarchyCode).HasMaxLength(500);
            entity.Property(x => x.Description).HasMaxLength(500);
        });

        modelBuilder.Entity<KnowledgeEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.AppId, x.CategoryCode });
            entity.HasIndex(x => new { x.AppId, x.IndexStatus });
            entity.Property(x => x.AppId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.CategoryCode).HasMaxLength(32).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Content).HasColumnType("text").IsRequired();
            entity.Property(x => x.Remark).HasMaxLength(1000);
            entity.Property(x => x.IndexErrorMessage).HasMaxLength(500);
            entity.Property(x => x.SegmentBuilderType).HasMaxLength(500);
            entity.Property(x => x.IndexStatus)
                .HasConversion(x => x.ToString(), x => Enum.Parse<IndexUpdateStatus>(x))
                .HasMaxLength(32)
                .IsRequired();

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Entries)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<KnowledgeEntryTag>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.KnowledgeEntryId, x.NormalizedValue }).IsUnique();
            entity.HasIndex(x => new { x.AppId, x.NormalizedValue });
            entity.Property(x => x.AppId).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Value).HasMaxLength(50).IsRequired();
            entity.Property(x => x.NormalizedValue).HasMaxLength(50).IsRequired();

            entity.HasOne(x => x.KnowledgeEntry)
                .WithMany(x => x.EntryTags)
                .HasForeignKey(x => x.KnowledgeEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}