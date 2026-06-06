using Identity.Host.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Host.Infrastructure
{
    public class UserConfigurationConfiguration : IEntityTypeConfiguration<Domain.UserConfiguration>
    {
        public void Configure(EntityTypeBuilder<Domain.UserConfiguration> builder)
        {
            builder.ToTable("UserConfigurations");
            builder.HasKey(x => new { x.UserId, x.Key });

            builder.Property(x => x.Key).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Value).IsRequired();
            builder.Property(x => x.Type).IsRequired().HasMaxLength(20);
            builder.Property(x => x.Service).IsRequired().HasMaxLength(50);
            builder.Property(x => x.Description).HasMaxLength(500);

            builder.HasOne(x => x.User)
                   .WithMany()
                   .HasForeignKey(x => x.UserId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
