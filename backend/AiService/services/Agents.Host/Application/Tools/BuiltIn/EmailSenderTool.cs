using System.ComponentModel;
using System.Text.Json;
using Frameworks.AgentToolAbstractions;
using MailKit.Security;
using Microsoft.SemanticKernel;
using MimeKit;

namespace Agents.Host.Application.Tools.BuiltIn;

public class EmailSenderTool : IAgentTool
{
    private readonly AgentToolContextAccessor _contextAccessor;

    public EmailSenderTool(AgentToolContextAccessor contextAccessor)
    {
        _contextAccessor = contextAccessor;
    }

    public string Name => "email_sender";

    public string Description =>
        "Sends an email via SMTP. " +
        "Requires tool variables configured in the application: " +
        "$(SmtpHost) — SMTP server hostname; " +
        "$(SmtpPort) — SMTP server port (default 587); " +
        "$(SmtpUsername) — SMTP username; " +
        "$(SmtpPassword) — SMTP password; " +
        "$(SmtpFromAddress) — sender email address; " +
        "$(SmtpFromName) — sender display name (optional, default 'AiService'); " +
        "$(DefaultNotifyEmail) — default recipient email(s) when 'to' parameter is not provided. " +
        "Multiple recipients can be separated by semicolon or comma.";

    public string InputDescription =>
        "Parameters: to(string, optional) — recipient email address (defaults to DefaultNotifyEmail variable); " +
        "subject(string, required) — email subject; " +
        "body(string, required) — email HTML body content.";

    public async Task<AgentToolExecutionResult> ExecuteAsync(
        AgentToolContext context,
        IReadOnlyDictionary<string, JsonElement> parameters,
        CancellationToken cancellationToken)
    {
        var to = AgentToolValueReader.GetOptionalString(parameters, "to");
        var subject = AgentToolValueReader.GetRequiredString(parameters, "subject");
        var body = AgentToolValueReader.GetRequiredString(parameters, "body");

        return await SendAsync(context, to, subject, body, cancellationToken);
    }

    [KernelFunction("email_sender")]
    [Description("Sends an email via SMTP. SMTP server configuration is read from tool variables.")]
    public async Task<AgentToolExecutionResult> SendEmailAsync(
        [Description("Recipient email address. If not provided, defaults to the DefaultNotifyEmail variable configured in tool variables.")]
        string? to,
        [Description("Email subject line.")]
        string subject,
        [Description("Email HTML body content.")]
        string body,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await SendAsync(_contextAccessor.Current, to, subject, body, cancellationToken);
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail(ex.Message);
        }
    }

    private async Task<AgentToolExecutionResult> SendAsync(
        AgentToolContext context,
        string? to,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        try
        {
            var variables = context.AgentToolVariables;

            var resolvedSubject = AgentToolVariableResolver.ReplaceString(subject, variables);
            var resolvedBody = AgentToolVariableResolver.ReplaceString(body, variables);

            var recipients = ResolveRecipients(to, variables);
            if (recipients.Count == 0)
            {
                return AgentToolExecutionResult.Fail(
                    "No recipient specified. Provide a 'to' parameter or configure DefaultNotifyEmail in tool variables.");
            }

            var smtpHost = GetRequiredVariable(variables, "SmtpHost");
            var smtpPortStr = GetOptionalVariable(variables, "SmtpPort") ?? "587";
            var smtpUsername = GetOptionalVariable(variables, "SmtpUsername");
            var smtpPassword = GetOptionalVariable(variables, "SmtpPassword");
            var fromAddress = GetRequiredVariable(variables, "SmtpFromAddress");
            var fromName = GetOptionalVariable(variables, "SmtpFromName") ?? "AiService";

            if (!int.TryParse(smtpPortStr, out var smtpPort))
            {
                smtpPort = 587;
            }

            using var smtp = new MailKit.Net.Smtp.SmtpClient();
            await smtp.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.SslOnConnect, cancellationToken);

            if (!string.IsNullOrEmpty(smtpUsername) && !string.IsNullOrEmpty(smtpPassword))
            {
                await smtp.AuthenticateAsync(smtpUsername, smtpPassword, cancellationToken);
            }

            foreach (var recipient in recipients)
            {
                var mime = new MimeMessage();
                mime.From.Add(new MailboxAddress(fromName, fromAddress));
                mime.To.Add(MailboxAddress.Parse(recipient));
                mime.Subject = resolvedSubject;

                var bodyBuilder = new BodyBuilder { HtmlBody = resolvedBody };
                mime.Body = bodyBuilder.ToMessageBody();

                await smtp.SendAsync(mime, cancellationToken);
            }

            await smtp.DisconnectAsync(true, cancellationToken);

            return AgentToolExecutionResult.Ok(
                $"Email sent successfully to {string.Join(", ", recipients)}");
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail($"Failed to send email: {ex.Message}");
        }
    }

    private static List<string> ResolveRecipients(string? to, IReadOnlyDictionary<string, string> variables)
    {
        var raw = to;
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = GetOptionalVariable(variables, "DefaultNotifyEmail");
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        return raw
            .Split([';', ',', '，', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string GetRequiredVariable(IReadOnlyDictionary<string, string> variables, string key)
    {
        if (variables.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        throw new InvalidOperationException(
            $"Required tool variable '{key}' is not configured. Please set it in the tool variables settings.");
    }

    private static string? GetOptionalVariable(IReadOnlyDictionary<string, string> variables, string key)
    {
        return variables.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
    }
}
