namespace Identity.Host.Application;

public interface IVerificationCodeService
{
    Task SendCodeAsync(string email);
    Task<bool> VerifyCodeAsync(string email, string code);
}
