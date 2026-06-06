namespace Identity.Host.Application.Email;

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody);
}
