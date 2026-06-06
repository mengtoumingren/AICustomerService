using Microsoft.Extensions.Options;
using MimeKit;
using MailKit.Security;

namespace Identity.Host.Application.Email;

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public SmtpEmailSender(IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName ?? string.Empty, _options.FromAddress));
        mime.To.Add(MailboxAddress.Parse(toEmail));
        mime.Subject = subject;

        var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
        mime.Body = bodyBuilder.ToMessageBody();

        try
        {
            using var smtp = new MailKit.Net.Smtp.SmtpClient();
            await smtp.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.SslOnConnect);

            if (!string.IsNullOrEmpty(_options.Username))
            {
                await smtp.AuthenticateAsync(_options.Username, _options.Password);
            }

            await smtp.SendAsync(mime);
            await smtp.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("发送邮件失败", ex);
        }
    }
}
