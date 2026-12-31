using Sleeptrack.Repositories;
using Sleeptrack.Services;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>Faux client de l'assistant.</summary>
public class FakeAssistantClient : IAssistantClient
{
    public bool IsConfigured { get; set; } = true;
    public List<string>? TopicIds { get; set; } = ["Scores"];
    public Exception? Failure { get; set; }
    public int Calls { get; private set; }
    public string? LastQuestion { get; private set; }
    public List<AssistantTopic>? LastDocumentation { get; private set; }

    public Task<List<string>?> SelectTopicsAsync(string question, List<AssistantTopic> topics,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        LastQuestion = question;
        LastDocumentation = topics;
        if (Failure != null) throw Failure;
        return Task.FromResult(TopicIds);
    }
}
