using Identity.Host.Domain;
using Microsoft.EntityFrameworkCore;

namespace Identity.Host.Infrastructure
{
    public class IdentityDbContext : DbContext
    {
        public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<UserOrganization> UserOrganizations { get; set; } = null!;
        public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
        public DbSet<Domain.UserConfiguration> UserConfigurations { get; set; } = null!;
        public DbSet<UserExternalLogin> UserExternalLogins { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfiguration(new UserEntityTypeConfiguration());
            modelBuilder.ApplyConfiguration(new UserConfigurationConfiguration());
            modelBuilder.ApplyConfiguration(new UserExternalLoginConfiguration());

            modelBuilder.Entity<UserOrganization>(builder =>
            {
                builder.ToTable("UserOrganizations");
                builder.HasKey(x => x.Id);
            });

            modelBuilder.Entity<RefreshToken>(builder =>
            {
                builder.ToTable("RefreshTokens");
                builder.HasKey(x => x.Id);
            });
        }
    }
}