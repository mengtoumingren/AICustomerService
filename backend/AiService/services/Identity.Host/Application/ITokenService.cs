using System;
using System.Security.Claims;

namespace Identity.Host.Application
{
    public interface ITokenService
    {
        string GenerateAccessToken(Guid userId, string account, string username, string? userSource = null);
        string GenerateRefreshToken();
    }
}