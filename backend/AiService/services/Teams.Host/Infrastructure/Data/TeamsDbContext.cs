using Microsoft.EntityFrameworkCore;
using Teams.Host.Domain.Entities;

namespace Teams.Host.Infrastructure.Data;

public class TeamsDbContext : DbContext
{
    public TeamsDbContext(DbContextOptions<TeamsDbContext> options) : base(options)
    {
    }

    public DbSet<Team> Teams { get; set; } = null!;
    public DbSet<TeamMember> TeamMembers { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Team>()
            .HasIndex(t => t.Code)
            .IsUnique();

        modelBuilder.Entity<TeamMember>()
            .HasIndex(x => new { x.TeamId, x.MemberAccountId })
            .IsUnique();
    }
}