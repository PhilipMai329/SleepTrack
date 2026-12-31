using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux scores.</summary>
    public interface ISleepScoreRepository : IRepository<SleepScore>
    {
        Task<List<SleepScore>> GetByUserAsync(string userId);

        Task<List<SleepScore>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to);

        Task<SleepScore?> GetByDateAsync(string userId, DateOnly date);

        Task<SleepScore?> GetLatestAsync(string userId);
    }
}
