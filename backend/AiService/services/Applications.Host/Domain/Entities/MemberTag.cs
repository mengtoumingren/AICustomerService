using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Applications.Host.Domain.Entities;

public class MemberTag
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ApplicationMemberId { get; set; }

    [ForeignKey(nameof(ApplicationMemberId))]
    public ApplicationMember ApplicationMember { get; set; } = null!;

    [Required]
    [MaxLength(64)]
    public string AppId { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string MemberAccount { get; private set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Dimension { get; private set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string TagValue { get; private set; } = string.Empty;

    protected MemberTag()
    {
    }

    public static MemberTag Create(ApplicationMember member, string appId, string dimension, string tagValue)
    {
        if (string.IsNullOrWhiteSpace(dimension))
            throw new InvalidOperationException("Dimension is required.");
        if (string.IsNullOrWhiteSpace(tagValue))
            throw new InvalidOperationException("Tag value is required.");

        return new MemberTag
        {
            ApplicationMemberId = member.Id,
            ApplicationMember = member,
            AppId = appId,
            MemberAccount = member.MemberAccount,
            Dimension = dimension.Trim(),
            TagValue = tagValue.Trim(),
        };
    }

    public void UpdateTagValue(string newTagValue)
    {
        if (string.IsNullOrWhiteSpace(newTagValue))
            throw new InvalidOperationException("Tag value is required.");
        TagValue = newTagValue.Trim();
    }
}
