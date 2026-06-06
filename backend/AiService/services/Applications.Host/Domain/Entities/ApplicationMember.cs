using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Applications.Host.Domain.Enums;

namespace Applications.Host.Domain.Entities;

public class ApplicationMember
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public AiApplication? Application { get; set; }

    [Required]
    public Guid MemberAccountId { get; set; }

    [Required]
    [MaxLength(100)]
    public string MemberAccount { get; private set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string MemberEmail { get; private set; } = string.Empty;

    public bool IsOwner { get; private set; }

    public bool IsAdmin { get; private set; }

    public ApplicationMemberStatus Status { get; private set; } = ApplicationMemberStatus.Enabled;

    public ServiceStatus TicketServiceStatus { get; private set; } = ServiceStatus.Disabled;

    public ServiceStatus CustomerServiceStatus { get; private set; } = ServiceStatus.Disabled;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    protected ApplicationMember()
    {
    }

    public static ApplicationMember Create(Guid applicationId, Guid memberAccountId, string memberAccount, string memberEmail, bool isOwner)
    {
        if (string.IsNullOrWhiteSpace(memberEmail))
        {
            throw new InvalidOperationException("Member email is required.");
        }

        return new ApplicationMember
        {
            ApplicationId = applicationId,
            MemberAccountId = memberAccountId,
            MemberAccount = memberAccount.Trim(),
            MemberEmail = memberEmail.Trim(),
            IsOwner = isOwner,
            Status = ApplicationMemberStatus.Enabled,
            TicketServiceStatus = ServiceStatus.Disabled,
            CustomerServiceStatus = ServiceStatus.Disabled,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public ICollection<MemberTag> Tags { get; set; } = new List<MemberTag>();

    public void EnableTicketService()
    {
        TicketServiceStatus = ServiceStatus.Enabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void DisableTicketService()
    {
        TicketServiceStatus = ServiceStatus.Disabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void EnableCustomerService()
    {
        CustomerServiceStatus = ServiceStatus.Enabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void DisableCustomerService()
    {
        CustomerServiceStatus = ServiceStatus.Disabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate(string memberAccount, string memberEmail)
    {
        MemberAccount = memberAccount.Trim();
        MemberEmail = memberEmail.Trim();
        Status = ApplicationMemberStatus.Enabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Disable()
    {
        Status = ApplicationMemberStatus.Disabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Enable()
    {
        Status = ApplicationMemberStatus.Enabled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAdmin()
    {
        IsAdmin = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveAdmin()
    {
        IsAdmin = false;
        UpdatedAt = DateTime.UtcNow;
    }
}