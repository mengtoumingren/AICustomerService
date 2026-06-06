using System;
using Identity.Host.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Host.Infrastructure
{
    public class UserEntityTypeConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Account).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Email).IsRequired().HasMaxLength(100);
            
            builder.HasIndex(x => x.Account).IsUnique();
            builder.HasIndex(x => x.Email).IsUnique();

            builder.HasOne(x => x.Organization)
                   .WithOne()
                   .HasForeignKey<UserOrganization>(o => o.UserId)
                   .OnDelete(DeleteBehavior.Cascade);

            var defaultAdminId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            string fixedSalt = "rN4R6qf8dKj2A8W1l1A+uQ=="; 
            string fixedHash = PasswordHasher.ComputeHash("admin", fixedSalt);

            builder.HasData(new 
            {
                Id = defaultAdminId,
                Account = "admin",
                Username = "Administrator",
                Email = "admin@localhost.com",
                PasswordHash = fixedHash,
                PasswordSalt = fixedSalt,
                IsActive = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }
    }
}