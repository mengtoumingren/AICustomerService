using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Teams.Host.Domain.Enums;

namespace Teams.Host.Domain.Entities;

public class TeamMember
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    public Guid TeamId { get; set; }
    
    [ForeignKey(nameof(TeamId))]
    public Team? Team { get; set; }
    
    [Required]
    public Guid MemberAccountId { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string MemberEmail { get; set; } = string.Empty;
    
    public MemberStatus Status { get; set; } = MemberStatus.Enabled;
    
    public JoinStatus JoinStatus { get; set; }
    
    public DateTime? JoinTime { get; set; }
}