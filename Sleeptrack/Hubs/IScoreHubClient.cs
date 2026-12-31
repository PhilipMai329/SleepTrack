using Sleeptrack.Services;

namespace Sleeptrack.Hubs
{
    /// <summary>Événements du score envoyés au navigateur.</summary>
    public interface IScoreHubClient
    {
        Task ScoreUpdated(ScoreUpdate update);
    }
}
