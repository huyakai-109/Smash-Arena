using System.Net;
using SmashArena.BusinessLogic.Dtos.Email;
using SmashArena.Common.Constants;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace SmashArena.BusinessLogic.Services
{
    // SMTP mail through MailKit, settings from the Email section. Templates are
    // HTML files under Templates/Email in the API's content root; {{Key}}
    // placeholders are replaced with HTML-encoded values.
    public interface IEmailService
    {
        Task<bool> Send(EmailMessageDto message, CancellationToken cancellationToken = default);

        Task<string> RenderTemplate(string templateName, IDictionary<string, string> values, CancellationToken cancellationToken = default);
    }

    public class EmailService(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<EmailService> logger) : IEmailService
    {
        private const string TemplateFolder = "Templates/Email";
        private const string LayoutTemplate = "_Layout";

        public async Task<bool> Send(EmailMessageDto message, CancellationToken cancellationToken = default)
        {
            var host = configuration[ConfigKeys.Email.Host];
            if (string.IsNullOrWhiteSpace(host))
            {
                logger.LogWarning("Email not sent: {Key} is not configured", ConfigKeys.Email.Host);
                return false;
            }

            var fromAddress = configuration[ConfigKeys.Email.FromAddress];
            if (string.IsNullOrWhiteSpace(fromAddress))
            {
                logger.LogWarning("Email not sent: {Key} is not configured", ConfigKeys.Email.FromAddress);
                return false;
            }

            var mime = new MimeMessage();
            mime.From.Add(new MailboxAddress(configuration[ConfigKeys.Email.FromName], fromAddress));
            mime.To.AddRange(message.To.Select(MailboxAddress.Parse));
            mime.Cc.AddRange(message.Cc.Select(MailboxAddress.Parse));
            mime.Bcc.AddRange(message.Bcc.Select(MailboxAddress.Parse));
            mime.Subject = message.Subject;

            var body = new BodyBuilder { HtmlBody = message.HtmlBody };
            foreach (var attachment in message.Attachments)
            {
                body.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
            }

            mime.Body = body.ToMessageBody();

            using var client = new SmtpClient();
            try
            {
                var port = configuration.GetValue(ConfigKeys.Email.Port, 587);
                var useSsl = configuration.GetValue(ConfigKeys.Email.UseSsl, false);
                await client.ConnectAsync(host, port, useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);

                var userName = configuration[ConfigKeys.Email.UserName];
                if (!string.IsNullOrEmpty(userName))
                {
                    await client.AuthenticateAsync(userName, configuration[ConfigKeys.Email.Password] ?? string.Empty, cancellationToken);
                }

                // MailKit 5: a message is sent through a SendRequest.
                await client.SendAsync(new SendRequest(mime), cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                // Recipients are personal data: log the count, not the addresses.
                logger.LogError(ex, "Sending email \"{Subject}\" to {RecipientCount} recipient(s) failed", message.Subject, message.To.Count);
                return false;
            }
            finally
            {
                if (client.IsConnected)
                {
                    await client.DisconnectAsync(true, CancellationToken.None);
                }
            }
        }

        public async Task<string> RenderTemplate(string templateName, IDictionary<string, string> values, CancellationToken cancellationToken = default)
        {
            var content = await ReadTemplate(templateName, cancellationToken);
            foreach (var (key, value) in values)
            {
                content = content.Replace($"{{{{{key}}}}}", WebUtility.HtmlEncode(value));
            }

            var layout = await ReadTemplate(LayoutTemplate, cancellationToken);
            return layout.Replace("{{Body}}", content);
        }

        private async Task<string> ReadTemplate(string name, CancellationToken cancellationToken)
        {
            // Template names are constants in code, never request input.
            var path = Path.Combine(environment.ContentRootPath, TemplateFolder, $"{name}.html");
            return await File.ReadAllTextAsync(path, cancellationToken);
        }
    }
}
