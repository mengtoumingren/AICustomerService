using Auditlog.Host.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Auditlog.Host.Infrastructure.Data;

public class AuditlogDbContext : DbContext
{
    public AuditlogDbContext(DbContextOptions<AuditlogDbContext> options) : base(options)
    {
    }

    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AuditLogEntry>(entity =>
        {
            entity.HasIndex(e => e.TenantId);
            entity.HasIndex(e => e.AccountId);
            entity.HasIndex(e => e.CustomerId);
            entity.HasIndex(e => e.TargetUserId);
            entity.HasIndex(e => e.ActionType);
            entity.HasIndex(e => e.Result);
            entity.HasIndex(e => e.ServiceName);
            entity.HasIndex(e => e.AppId);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.ActionTime);

            entity.HasIndex(e => new { e.TenantId, e.ActionTime });
            entity.HasIndex(e => new { e.AccountId, e.ActionTime });
            entity.HasIndex(e => new { e.ServiceName, e.ActionType, e.ActionTime });
            entity.HasIndex(e => new { e.Result, e.ActionTime });
        });
    }
}
