using Microsoft.Extensions.Localization;
using Sleeptrack.Resources;

namespace Sleeptrack.Repositories
{
    /// <summary>Documentation publique de l'assistant.</summary>
    public class AssistantDocumentationRepository : IAssistantDocumentationRepository
    {
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AssistantDocumentationRepository(IStringLocalizer<SharedResource> localizer)
        {
            _localizer = localizer;
        }

        public List<AssistantTopic> GetTopics()
        {
            var topics = new List<AssistantTopic>();
            foreach (var id in new[] { "Scores", "Habits", "Reports", "Credits", "Mascot", "Languages", "Account", "Security", "Data", "Content" })
            {
                topics.Add(new AssistantTopic
                {
                    Id = id,
                    Title = _localizer["Assistant_Doc_" + id + "_Title"],
                    Content = _localizer["Assistant_Doc_" + id]
                });
            }
            return topics;
        }
    }
}
