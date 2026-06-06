using Conversation.Host.Domain.Entities;
using Conversation.Host.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Conversation.Host.Infrastructure.Data;

public class ConversationDbContext : DbContext
{
    public ConversationDbContext(DbContextOptions<ConversationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ConversationSession> ConversationSessions => Set<ConversationSession>();
    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();
    public DbSet<ConversationReadState> ConversationReadStates => Set<ConversationReadState>();
    public DbSet<ConversationServiceRecord> ConversationServiceRecords => Set<ConversationServiceRecord>();
    public DbSet<HumanServiceQueueEntry> HumanServiceQueueEntries => Set<HumanServiceQueueEntry>();
    public DbSet<AiAssistantMessage> AiAssistantMessages => Set<AiAssistantMessage>();

    public DbSet<ConversationPlugin> ConversationPlugins => Set<ConversationPlugin>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConversationSession>(entity =>
        {
            entity.ToTable("ConversationSessions");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.CustomerId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.AgentUserId).HasMaxLength(100);
            entity.Property(item => item.AccessState).HasConversion<string>().HasMaxLength(32);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(item => item.IsCustomerOnline).HasDefaultValue(false);
            entity.HasIndex(item => new { item.AppId, item.CustomerId }).IsUnique();
            entity.HasIndex(item => new { item.AppId, item.Status, item.AccessState });
        });

        modelBuilder.Entity<ConversationMessage>(entity =>
        {
            entity.ToTable("ConversationMessages");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.CustomerId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.SenderId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.MessageContent).HasColumnType("text").IsRequired();
            entity.Property(item => item.SenderType).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(item => new { item.ConversationSessionId, item.Id });
            entity.HasIndex(item => new { item.AppId, item.CustomerId, item.SentAtUtc });
        });

        modelBuilder.Entity<ConversationReadState>(entity =>
        {
            entity.ToTable("ConversationReadStates");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.UserId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.UserType).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(item => new { item.ConversationSessionId, item.UserType, item.UserId }).IsUnique();
        });

        modelBuilder.Entity<ConversationServiceRecord>(entity =>
        {
            entity.ToTable("ConversationServiceRecords");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.AgentUserId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.EndType).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(item => new { item.ConversationSessionId, item.StartedAtUtc });
            entity.HasIndex(item => new { item.AppId, item.AgentUserId, item.StartedAtUtc });
        });

        modelBuilder.Entity<HumanServiceQueueEntry>(entity =>
        {
            entity.ToTable("HumanServiceQueueEntries");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.CustomerId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.DispatchStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(item => item.AssignedAgentUserId).HasMaxLength(100);
            entity.HasIndex(item => item.ConversationSessionId).IsUnique();
            entity.HasIndex(item => new { item.AppId, item.RequestedAtUtc });
        });

        modelBuilder.Entity<AiAssistantMessage>(entity =>
        {
            entity.ToTable("AiAssistantMessages");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedOnAdd();
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.Role).HasConversion<string>().HasMaxLength(32);
            entity.Property(item => item.RoleId).HasMaxLength(100).IsRequired();
            entity.Property(item => item.MessageContent).HasColumnType("text").IsRequired();
            entity.HasIndex(item => new { item.ConversationSessionId, item.Id });
        });

        modelBuilder.Entity<ConversationPlugin>(entity =>
        {
            entity.ToTable("ConversationPlugins");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.AppId).HasMaxLength(64).IsRequired();
            entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(500);
            entity.Property(item => item.Prompt).HasColumnType("text");
            entity.Property(item => item.SourceCode).HasColumnType("text").IsRequired();
            entity.Property(item => item.MessageTypes).HasMaxLength(500).IsRequired();
            entity.HasIndex(item => new { item.AppId, item.IsEnabled });
        });
    }
}