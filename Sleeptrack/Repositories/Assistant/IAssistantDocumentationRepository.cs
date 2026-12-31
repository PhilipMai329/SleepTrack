namespace Sleeptrack.Repositories
{
    public class AssistantTopic
    {
        public string Id { get; init; } = "";
        public string Title { get; init; } = "";
        public string Content { get; init; } = "";
    }

    /// <summary>Contrat de la documentation de l'assistant.</summary>
    public interface IAssistantDocumentationRepository
    {
        List<AssistantTopic> GetTopics();
    }
}
