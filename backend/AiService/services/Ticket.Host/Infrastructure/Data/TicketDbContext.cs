using Microsoft.EntityFrameworkCore;
using TicketEntity = Ticket.Host.Domain.Entities.Ticket;
using Ticket.Host.Domain.Entities;

namespace Ticket.Host.Infrastructure.Data;

public class TicketDbContext : DbContext
{
    public TicketDbContext(DbContextOptions<TicketDbContext> options) : base(options) { }

    public DbSet<TicketEntity> Tickets => Set<TicketEntity>();
    public DbSet<TicketReply> TicketReplies => Set<TicketReply>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TicketEntity>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TicketNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.AppId).HasMaxLength(64).IsRequired();
            entity.Property(x => x.CustomerId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Content).IsRequired();
            entity.Property(x => x.AssignedAgentUserId).HasMaxLength(100);
            entity.HasIndex(x => x.TicketNumber).IsUnique();
            entity.HasIndex(x => new { x.AppId, x.Status });
            entity.HasMany(x => x.Replies)
                .WithOne(x => x.Ticket)
                .HasForeignKey(x => x.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TicketReply>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Content).IsRequired(false);
            entity.Property(x => x.Note).HasMaxLength(2000);
            entity.Property(x => x.AgentUserId).HasMaxLength(100).IsRequired();
        });

    }
}
