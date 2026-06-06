using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace Frameworks.ServiceCommunication;

public static class SignatureHelper
{
    public static string GenerateSignature(string secretKey, string timestamp, string nonce, string path)
    {
        var payload = $"{path}:{timestamp}:{nonce}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToBase64String(hash);
    }
}
