namespace Identity.Host.Application.Dtos
{
    public class LoginDto
    {
        public string Account { get; set; } = null!;
        public string Password { get; set; } = null!;
    }

    public class TokenDto
    {
        public string AccessToken { get; set; } = null!;
        public string RefreshToken { get; set; } = null!;
    }

    public class RefreshTokenDto
    {
        public string RefreshToken { get; set; } = null!;
    }

    public class RegisterDto
    {
        public string Account { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string VerificationCode { get; set; } = null!;
    }

    public class SendVerificationCodeDto
    {
        public string Email { get; set; } = null!;
    }

    public class ChangePasswordDto
    {
        public string OldPassword { get; set; } = null!;
        public string NewPassword { get; set; } = null!;
        public string VerificationCode { get; set; } = null!;
    }
}