using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;

namespace Frameworks.Authentication
{
    public static class AiClaimTypes
    {
        public const string UserSource = "user_source";
        public const string AppId = "app_id";
        public const string ApplicationId = "application_id";
    }

    public static class AiUserSources
    {
        public const string Platform = "platform";
        public const string Application = "application";
        public const string External = "external";
    }

    public static class AiPolicies
    {
        public const string PlatformOnly = "platform-only";
        public const string ApplicationOnly = "application-only";
        public const string PlatformOrApplication = "platform-or-application";
    }

    public interface ICurrentUser
    {
        Guid Id { get; }
        string SubjectId { get; }
        string Account { get; }
        string Username { get; }
        string AppId { get; }
        string UserSource { get; }
        string CompleteUserId { get; }
        bool IsAuthenticated { get; }
    }

    public class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUser(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

        public string SubjectId
        {
            get
            {
                return GetSubjectId(_httpContextAccessor.HttpContext?.User);
            }
        }

        public Guid Id
        {
            get
            {
                if (Guid.TryParse(SubjectId, out var id))
                {
                    return id;
                }

                return Guid.Empty;
            }
        }

        public string Account
        {
            get
            {
                return _httpContextAccessor.HttpContext?.User?.FindFirst(JwtRegisteredClaimNames.UniqueName)?.Value
                    ?? _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value
                    ?? string.Empty;
            }
        }

        public string Username
        {
            get
            {
                return _httpContextAccessor.HttpContext?.User?.FindFirst(JwtRegisteredClaimNames.Name)?.Value ?? string.Empty;
            }
        }

        public string AppId
        {
            get
            {
                return _httpContextAccessor.HttpContext?.User?.FindFirst(AiClaimTypes.AppId)?.Value ?? string.Empty;
            }
        }

        public string UserSource
        {
            get
            {
                var explicitSource = _httpContextAccessor.HttpContext?.User?.FindFirst(AiClaimTypes.UserSource)?.Value;
                if (!string.IsNullOrWhiteSpace(explicitSource))
                {
                    return explicitSource;
                }

                return string.IsNullOrWhiteSpace(AppId) ? AiUserSources.Platform : AiUserSources.Application;
            }
        }

        public string CompleteUserId => BuildCompleteUserId(AppId, UserSource, SubjectId);

        public static string BuildCompleteUserId(string? appId, string? userSource, string? subjectId)
        {
            if (string.IsNullOrWhiteSpace(subjectId))
            {
                return string.Empty;
            }

            var normalizedAppId = string.IsNullOrWhiteSpace(appId) ? "global" : appId.Trim();
            var normalizedSource = string.IsNullOrWhiteSpace(userSource) ? AiUserSources.Platform : userSource.Trim();

            return $"{normalizedAppId}:{normalizedSource}:{subjectId.Trim()}";
        }

        private static string GetSubjectId(ClaimsPrincipal? principal)
        {
            return principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? string.Empty;
        }
    }
}