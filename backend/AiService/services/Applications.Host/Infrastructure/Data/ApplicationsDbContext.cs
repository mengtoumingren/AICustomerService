using Applications.Host.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Applications.Host.Infrastructure.Data
{
    public class ApplicationsDbContext : DbContext
    {
        public ApplicationsDbContext(DbContextOptions<ApplicationsDbContext> options)
            : base(options)
        {
        }

        public DbSet<AiApplication> Applications { get; set; } = null!;
        public DbSet<ApplicationConfiguration> ApplicationConfigurations { get; set; } = null!;
        public DbSet<ApplicationMember> ApplicationMembers { get; set; } = null!;
        public DbSet<ClientLoginConfiguration> ClientLoginConfigurations { get; set; } = null!;
        public DbSet<CustomerLoginRecord> CustomerLoginRecords { get; set; } = null!;
        public DbSet<CustomerRefreshToken> CustomerRefreshTokens { get; set; } = null!;
        public DbSet<PiiDetectionRule> PiiDetectionRules { get; set; } = null!;
        public DbSet<MemberTag> MemberTags { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AiApplication>()
                .HasIndex(x => x.AppId)
                .IsUnique();

            modelBuilder.Entity<ApplicationConfiguration>()
                .HasIndex(x => x.ApplicationId)
                .IsUnique();

            modelBuilder.Entity<ClientLoginConfiguration>(entity =>
            {
                entity.HasIndex(x => x.ApplicationId).IsUnique();

                entity.Property(e => e.AllowedFramingDomains)
                    .HasColumnType("text[]");
            });

            modelBuilder.Entity<ApplicationMember>()
                .HasIndex(x => new { x.ApplicationId, x.MemberAccountId })
                .IsUnique();

            modelBuilder.Entity<ClientLoginConfiguration>()
                .HasIndex(x => x.ApplicationId)
                .IsUnique();

            modelBuilder.Entity<CustomerRefreshToken>()
                .HasIndex(x => x.Token)
                .IsUnique();

            modelBuilder.Entity<AiApplication>()
                .HasMany(x => x.Members)
                .WithOne(x => x.Application)
                .HasForeignKey(x => x.ApplicationId);

            modelBuilder.Entity<AiApplication>()
                .HasOne(x => x.Configuration)
                .WithOne(x => x.Application)
                .HasForeignKey<ApplicationConfiguration>(x => x.ApplicationId)
                .IsRequired(false);

            modelBuilder.Entity<AiApplication>()
                .HasOne(x => x.ClientLoginConfiguration)
                .WithOne(x => x.Application)
                .HasForeignKey<ClientLoginConfiguration>(x => x.ApplicationId);

            modelBuilder.Entity<AiApplication>()
                .HasMany(x => x.LoginRecords)
                .WithOne(x => x.Application)
                .HasForeignKey(x => x.ApplicationId);

            modelBuilder.Entity<PiiDetectionRule>()
                .HasIndex(x => new { x.ApplicationId, x.Name })
                .IsUnique();

            modelBuilder.Entity<AiApplication>()
                .HasMany(x => x.PiiDetectionRules)
                .WithOne(x => x.Application)
                .HasForeignKey(x => x.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MemberTag>(entity =>
            {
                entity.HasIndex(x => new { x.ApplicationMemberId, x.Dimension }).IsUnique();
                entity.HasOne(x => x.ApplicationMember)
                    .WithMany(x => x.Tags)
                    .HasForeignKey(x => x.ApplicationMemberId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}