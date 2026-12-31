namespace Sleeptrack.Services
{
    public sealed record EmailAttachment(string FileName, byte[] Content, string ContentType);

    public sealed record EmailMessage(
        string To,
        string Subject,
        string TextBody,
        string? HtmlBody = null,
        IReadOnlyList<EmailAttachment>? Attachments = null);

    public class EmailNotConfiguredException : InvalidOperationException
    {
        public EmailNotConfiguredException()
            : base("L'envoi de courriels n'est pas configuré (Email:Smtp:Host ou Email:PickupDirectory).")
        {
        }
    }

    /// <summary>Contrat d'envoi des courriels.</summary>
    public interface IEmailService
    {
        Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
    }
}
