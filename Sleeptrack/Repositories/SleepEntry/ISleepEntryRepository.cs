using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux nuits.</summary>
    public interface ISleepEntryRepository : IRepository<SleepEntry>
    {
        Task<List<SleepEntry>> GetByUserAsync(string userId);

        Task<PagedList<SleepEntry>> GetPageByUserAsync(string userId, DateOnly? from, DateOnly? to, PageRequest page);

        Task<List<SleepEntry>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to);

        Task<bool> ExistsForDateAsync(string userId, DateOnly date, string? excludeId = null);
    }
}
