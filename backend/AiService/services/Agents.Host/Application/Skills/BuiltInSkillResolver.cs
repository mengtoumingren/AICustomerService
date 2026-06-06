using System.Collections.Concurrent;
using Agents.Host.Application.Dtos;
using Agents.Host.Domain.Enums;

namespace Agents.Host.Application.Skills;

/// <summary>
/// Resolves all registered <see cref="BuiltInSkill"/> instances and caches
/// them as <see cref="SkillDto"/> on first access. Intended to be registered
/// as a singleton so the skill list is resolved once per service lifetime.
/// </summary>
public class BuiltInSkillResolver
{
    private static readonly ConcurrentDictionary<Guid, SkillDto> Cache = new();

    private readonly IEnumerable<BuiltInSkill> _builtInSkills;

    public BuiltInSkillResolver(IEnumerable<BuiltInSkill> builtInSkills)
    {
        _builtInSkills = builtInSkills;
    }

    /// <summary>
    /// Returns all built-in skills converted to <see cref="SkillDto"/>.
    /// The result is cached in memory after the first call.
    /// </summary>
    public IReadOnlyCollection<SkillDto> Resolve()
    {
        if (Cache.Count > 0)
        {
            return Cache.Values.ToList();
        }

        var skills = _builtInSkills.Select(skill =>
        {
            var id = Guid.NewGuid();
            var utcNow = DateTime.UtcNow;

            return new SkillDto
            {
                Id = id,
                AppId = string.Empty,
                Name = skill.Name,
                Description = skill.Description,
                Content = skill.Content,
                Status = AgentSkillStatus.Enabled,
                AvailableScopes = skill.AvailableScopes,
                CreatedAtUtc = utcNow,
                UpdatedAtUtc = utcNow,
            };
        }).ToList();

        foreach (var skill in skills)
        {
            Cache.TryAdd(skill.Id, skill);
        }

        return skills;
    }

    /// <summary>
    /// Clears the cache. Useful for testing or hot-reload scenarios.
    /// </summary>
    public static void ClearCache()
    {
        Cache.Clear();
    }
}
