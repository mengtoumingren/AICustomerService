using Frameworks.Redis;
using Identity.Host.Application.Email;
using Microsoft.Extensions.Caching.Distributed;

namespace Identity.Host.Application;

public class VerificationCodeService : IVerificationCodeService
{
    private readonly IEmailSender _emailSender;
    private readonly IDistributedCache _cache;

    public VerificationCodeService(IEmailSender emailSender, IDistributedCache cache)
    {
        _emailSender = emailSender;
        _cache = cache;
    }

    private const string CooldownKeyPrefix = "verification_code_cooldown:";
    private static readonly TimeSpan CooldownDuration = TimeSpan.FromSeconds(60);

    public async Task SendCodeAsync(string email)
    {
        var cooldownKey = $"{CooldownKeyPrefix}{email}";
        var cooldownValue = await _cache.GetStringSafeAsync(cooldownKey);
        if (!string.IsNullOrWhiteSpace(cooldownValue) &&
            long.TryParse(cooldownValue, out var cooldownTicks))
        {
            var elapsed = DateTime.UtcNow.Ticks - cooldownTicks;
            var remaining = CooldownDuration - TimeSpan.FromTicks(Math.Max(elapsed, 0));
            if (remaining > TimeSpan.Zero)
            {
                throw new InvalidOperationException($"请 {Math.Ceiling(remaining.TotalSeconds)} 秒后再试");
            }
        }

        var code = Random.Shared.Next(100000, 999999).ToString();

        try
        {
            await _cache.SetStringAsync(
                $"verification_code:{email}",
                code,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                });
        }
        catch
        {
            // Cache write failure is non-fatal — email delivery takes precedence.
        }

        try
        {
            await _cache.SetStringAsync(
                cooldownKey,
                DateTime.UtcNow.Ticks.ToString(),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = CooldownDuration
                });
        }
        catch
        {
            // Cooldown cache write failure is non-fatal.
        }

        var subject = "AiService 注册验证码";
        var body = $"""
            <div style="max-width:480px;margin:0 auto;padding:24px;font-family:'Segoe UI',sans-serif">
                <div style="text-align:center;padding:24px 0;border-bottom:1px solid #e1e4e8">
                    <h1 style="font-size:20px;margin:0;color:#0969da">AiService</h1>
                </div>
                <div style="padding:24px 0">
                    <p style="font-size:14px;color:#24292f">您的验证码是：</p>
                    <div style="text-align:center;padding:16px 0">
                        <span style="display:inline-block;padding:12px 32px;font-size:28px;font-weight:700;letter-spacing:6px;background:#f6f8fa;border:1px solid #d0d7de;border-radius:6px;color:#0969da">{code}</span>
                    </div>
                    <p style="font-size:12px;color:#656d76">验证码 5 分钟内有效，如非本人操作请忽略此邮件。</p>
                </div>
                <div style="border-top:1px solid #e1e4e8;padding:16px 0;text-align:center;font-size:11px;color:#656d76">
                    <p>此邮件由系统自动发送，请勿回复。</p>
                </div>
            </div>
            """;

        await _emailSender.SendAsync(email, subject, body);
    }

    public async Task<bool> VerifyCodeAsync(string email, string code)
    {
        var key = $"verification_code:{email}";
        var storedCode = await _cache.GetStringSafeAsync(key);
        if (string.IsNullOrEmpty(storedCode) || storedCode != code)
        {
            return false;
        }

        try
        {
            await _cache.RemoveAsync(key);
        }
        catch
        {
            // Cache remove failure is non-fatal — entry will expire naturally.
        }

        return true;
    }
}
