using Microsoft.AspNetCore.SignalR;
using Sleeptrack.Hubs;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Diffusion des scores par SignalR.</summary>
    public class SignalRScoreNotifier : IScoreNotifier
    {
        private readonly IHubContext<ScoreHub, IScoreHubClient> _hub;
        private readonly ISleepScoreRepository _scores;
        private readonly MascotService _mascot;
        private readonly ILogger<SignalRScoreNotifier> _logger;

        public SignalRScoreNotifier(IHubContext<ScoreHub, IScoreHubClient> hub, ISleepScoreRepository scores,
            MascotService mascot, ILogger<SignalRScoreNotifier> logger)
        {
            _hub = hub;
            _scores = scores;
            _mascot = mascot;
            _logger = logger;
        }

        public async Task ScoreChangedAsync(string userId)
        {
            try
            {
                var latest = await _scores.GetLatestAsync(userId);
                var mascot = _mascot.GetState(latest?.TotalScore);

                var update = new ScoreUpdate(
                    latest?.Date.ToString("yyyy-MM-dd"),
                    latest?.TotalScore,
                    latest?.DurationScore,
                    latest?.QualityScore,
                    latest?.RoutineScore,
                    mascot.Id,
                    mascot.Key);

                await _hub.Clients.Group(ScoreHub.GroupFor(userId)).ScoreUpdated(update);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Notification du score impossible pour l'utilisateur {UserId}.", userId);
            }
        }
    }
}
