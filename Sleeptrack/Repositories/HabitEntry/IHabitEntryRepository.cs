using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès aux habitudes.</summary>
    public interface IHabitEntryRepository : IRepository<HabitEntry>
    {
        Task<List<HabitEntry>> GetByUserAsync(string userId);

        Task<PagedList<HabitEntry>> GetPageByUserAsync(string userId, DateOnly? from, DateOnly? to, PageRequest page);

        Task<List<HabitEntry>> GetBetweenDatesAsync(string userId, DateOnly from, DateOnly to);

        Task<HabitEntry?> GetByDateAsync(string userId, DateOnly date);

        Task<bool> ExistsForDateAsync(string userId, DateOnly date, string? excludeId = null);
    }
}
