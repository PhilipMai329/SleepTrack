using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Contrat du fournisseur de l'assistant.</summary>
    public interface IAssistantClient
    {
        bool IsConfigured { get; }

        Task<List<string>?> SelectTopicsAsync(string question, List<AssistantTopic> topics,
            CancellationToken cancellationToken = default);
    }
}
