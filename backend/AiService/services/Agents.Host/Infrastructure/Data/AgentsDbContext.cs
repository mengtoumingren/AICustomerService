using Agents.Host.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Agents.Host.Infrastructure.Data;

public class AgentsDbContext : DbContext
{
    public AgentsDbContext(DbContextOptions<AgentsDbContext> options)
        : base(options)
    {
    }

    public DbSet<AgentDefinition> AgentDefinitions => Set<AgentDefinition>();
    public DbSet<AgentSkill> AgentSkills => Set<AgentSkill>();
    public DbSet<AgentToolVariable> AgentToolVariables => Set<AgentToolVariable>();
    public DbSet<CustomTool> CustomTools => Set<CustomTool>();
    public DbSet<AgentCallRecord> AgentCallRecords => Set<AgentCallRecord>();
    public DbSet<ModelProvider> ModelProviders => Set<ModelProvider>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AgentDefinition>()
            .HasIndex(x => new { x.OwnerAccountId, x.AppId })
            .IsUnique();

        modelBuilder.Entity<AgentSkill>()
            .HasIndex(x => x.AppId);

        modelBuilder.Entity<AgentSkill>()
            .HasIndex(x => new { x.AppId, x.Name })
            .IsUnique();

        modelBuilder.Entity<AgentToolVariable>()
            .HasIndex(x => x.AppId);

        modelBuilder.Entity<AgentToolVariable>()
            .HasIndex(x => new { x.AppId, x.Name })
            .IsUnique();

        modelBuilder.Entity<CustomTool>()
            .HasIndex(x => x.AppId);

        modelBuilder.Entity<AgentCallRecord>()
            .HasIndex(x => x.AppId)
            .IsUnique();

        modelBuilder.Entity<ModelProvider>()
            .HasIndex(x => x.AppId);

        modelBuilder.Entity<ModelProvider>()
            .HasIndex(x => new { x.AppId, x.ProviderCode })
            .IsUnique();
    }
}