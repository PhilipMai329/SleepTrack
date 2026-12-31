using Sleeptrack.Services;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Faux client de résumé IA.</summary>
public class FakeAiSummaryClient : IAiSummaryClient
{
    public string? Template { get; set; }
    public Exception? Failure { get; set; }
    public AiSummaryInput? LastInput { get; private set; }
    public int Calls { get; private set; }

    public Task<string?> GenerateAsync(AiSummaryInput input, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastInput = input;
        if (Failure != null) throw Failure;
        return Task.FromResult(Template);
    }
}
