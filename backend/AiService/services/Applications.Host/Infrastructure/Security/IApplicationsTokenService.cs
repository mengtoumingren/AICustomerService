namespace Applications.Host.Infrastructure.Security;

public interface IApplicationsTokenService
{
    string GenerateAccessToken(Guid applicationId, string appId, string customerId, string customerName);
    string GenerateRefreshToken();
}