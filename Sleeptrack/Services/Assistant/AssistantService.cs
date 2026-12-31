using Microsoft.Extensions.Localization;
using Sleeptrack.Dtos;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Assistant d'aide.</summary>
    public class AssistantService
    {
        private const int MaximumTopics = 3;

        private readonly IAssistantDocumentationRepository _documentation;
        private readonly IAssistantClient _client;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly ILogger<AssistantService> _logger;

        public AssistantService(IAssistantDocumentationRepository documentation, IAssistantClient client,
            IStringLocalizer<SharedResource> localizer, ILogger<AssistantService> logger)
        {
            _documentation = documentation;
            _client = client;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task<AssistantAnswerDto> AskAsync(string question, CancellationToken cancellationToken = default)
        {
            try
            {
                var topics = _documentation.GetTopics();
                var ids = _client.IsConfigured
                    ? await _client.SelectTopicsAsync(question.Trim(), topics, cancellationToken)
                    : AssistantKeywordMatcher.SelectTopics(question, topics.Select(topic => topic.Id));
                if (ids == null || ids.Count > MaximumTopics || ids.Any(id => topics.All(topic => topic.Id != id)))
                {
                    return Unavailable();
                }

                if (ids.Count == 0)
                {
                    return new AssistantAnswerDto
                    {
                        Answer = _localizer["Assistant_OutOfScope"],
                        Status = AssistantAnswerStatus.OutOfScope
                    };
                }

                var selected = ids.Distinct().Select(id => topics.Single(topic => topic.Id == id)).ToList();
                return new AssistantAnswerDto
                {
                    Answer = string.Join("\n\n", selected.Select(topic => topic.Content)),
                    Status = AssistantAnswerStatus.Answered,
                    Sources = selected.Select(topic => topic.Title).ToList()
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogWarning("Assistant indisponible ({ErrorType}).", exception.GetType().Name);
                return Unavailable();
            }
        }

        private AssistantAnswerDto Unavailable() => new()
        {
            Answer = _localizer["Assistant_Unavailable"],
            Status = AssistantAnswerStatus.Unavailable
        };
    }
}
