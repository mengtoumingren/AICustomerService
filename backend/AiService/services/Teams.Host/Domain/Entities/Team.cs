using System.ComponentModel.DataAnnotations;

namespace Teams.Host.Domain.Entities;

public class Team
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;
    
    [Required]
    public Guid OwnerAccountId { get; set; }

    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
}