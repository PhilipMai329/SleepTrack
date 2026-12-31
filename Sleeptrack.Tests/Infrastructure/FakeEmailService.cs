using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Sleeptrack.Services;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Faux service de courriel.</summary>
public sealed class FakeEmailService : IEmailService
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public List<EmailMessage> SentTo(string email) =>
        Sent.Where(message => string.Equals(message.To, email, StringComparison.OrdinalIgnoreCase)).ToList();

    public string LastResetTokenFor(string email)
    {
        var message = SentTo(email).Last();
        var match = Regex.Match(message.TextBody, @"[?&]token=([^\s&]+)");
        Assert.True(match.Success, "Aucun lien de réinitialisation dans le courriel.");
        return Uri.UnescapeDataString(match.Groups[1].Value);
    }
}
