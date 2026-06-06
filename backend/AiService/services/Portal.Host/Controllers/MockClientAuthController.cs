using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Portal.Host.Models;

namespace Portal.Host.Controllers;

[ApiController]
[Route("auth/mock")]
public class MockClientAuthController : ControllerBase
{
    private readonly IMemoryCache _memoryCache;

    public MockClientAuthController(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache;
    }

    [HttpPost]
    public IActionResult Authenticate([FromBody] MockClientAuthRequest request)
    {
        if (!_memoryCache.TryGetValue<CustomerPortalAuthTicket>(GetTicketCacheKey(request.AppId, request.CredentialCode), out var ticket) || ticket == null)
        {
            return NotFound(new { message = "Credential ticket not found." });
        }

        var expectedSignature = GenerateSignature(ticket.ClientSecret, request.CredentialCode);
        if (!string.Equals(expectedSignature, request.Signature, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Signature is invalid." });
        }

        return Ok(new MockClientAuthResponse
        {
            CustomerId = ticket.CustomerId,
            CustomerName = ticket.CustomerName
        });
    }

    private static string GetTicketCacheKey(string appId, string credentialCode)
    {
        return $"portal:client-auth:{appId}:{credentialCode}";
    }

    private static string GenerateSignature(string secret, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}