using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de lecture des scores.</summary>
    public interface ISleepScoreService
    {
        Task<List<SleepScoreDto>> GetByUserAsync(string userId, DateOnly? from, DateOnly? to);

        Task<SleepScoreDto?> GetByDateAsync(string userId, DateOnly date);

        Task<LatestScoreDto> GetLatestAsync(string userId);

        Task<ScoreSummaryDto> GetSummaryAsync(string userId, int days, DateOnly today);

        Task<List<NightPointDto>> GetNightsAsync(string userId, int days, DateOnly today);
    }
}
