using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Applications.Host.Domain.Entities;

public class ApplicationConfiguration
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public AiApplication? Application { get; set; }

    [Range(1, 720)]
    public int SessionWindowHours { get; private set; } = 24;

    [Range(1, 10000)]
    public int MaxMemberCount { get; private set; } = 20;

    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public void Update(int sessionWindowHours, int? maxMemberCount)
    {
        if (sessionWindowHours <= 0)
        {
            throw new InvalidOperationException("Session window hours must be greater than 0.");
        }

        SessionWindowHours = sessionWindowHours;

        if (maxMemberCount.HasValue)
        {
            if (maxMemberCount.Value <= 0)
            {
                throw new InvalidOperationException("Max member count must be greater than 0.");
            }

            MaxMemberCount = maxMemberCount.Value;
        }

        UpdatedAt = DateTime.UtcNow;
    }
}