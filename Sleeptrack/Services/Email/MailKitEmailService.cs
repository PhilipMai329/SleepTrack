using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Sleeptrack.Services
{
    /// <summary>Envoi des courriels avec MailKit.</summary>
    public class MailKitEmailService : IEmailService
    {
        private const string PickupFromAddress = "no-reply@sleeptrack.local";

        private readonly EmailOptions _options;
        private readonly ILogger<MailKitEmailService> _logger;

        public MailKitEmailService(IOptions<EmailOptions> options, ILogger<MailKitEmailService> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(_options.Smtp.Host))
            {
                if (string.IsNullOrWhiteSpace(_options.FromAddress))
                {
                    throw new EmailNotConfiguredException();
                }

                await SendWithSmtpAsync(BuildMessage(message, _options.FromAddress), cancellationToken);
                return;
            }

            if (!string.IsNullOrWhiteSpace(_options.PickupDirectory))
            {
                var fromAddress = string.IsNullOrWhiteSpace(_options.FromAddress) ? PickupFromAddress : _options.FromAddress;
                await WriteToPickupDirectoryAsync(BuildMessage(message, fromAddress), cancellationToken);
                return;
            }

            throw new EmailNotConfiguredException();
        }

        private MimeMessage BuildMessage(EmailMessage message, string fromAddress)
        {
            var mime = new MimeMessage();
            mime.From.Add(new MailboxAddress(_options.FromName, fromAddress));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;
            var body = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody };
            foreach (var attachment in message.Attachments ?? [])
            {
                body.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
            }

            mime.Body = body.ToMessageBody();
            return mime;
        }

        private async Task SendWithSmtpAsync(MimeMessage message, CancellationToken cancellationToken)
        {
            var smtp = _options.Smtp;
            var security = Enum.TryParse<SecureSocketOptions>(smtp.Security, ignoreCase: true, out var parsed)
                ? parsed
                : SecureSocketOptions.Auto;

            using var client = new SmtpClient { Timeout = smtp.TimeoutSeconds * 1000 };
            await client.ConnectAsync(smtp.Host, smtp.Port, security, cancellationToken);

            if (!string.IsNullOrEmpty(smtp.Username))
            {
                await client.AuthenticateAsync(smtp.Username, smtp.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Courriel {MessageId} envoyé par SMTP.", message.MessageId);
        }

        private async Task WriteToPickupDirectoryAsync(MimeMessage message, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(_options.PickupDirectory);
            var path = Path.Combine(_options.PickupDirectory, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.eml");

            await message.WriteToAsync(path, cancellationToken);
            _logger.LogInformation("Courriel {MessageId} écrit dans le dossier de dépôt : {Path}.", message.MessageId, path);
        }
    }
}
