using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion des habitudes.</summary>
    public interface IHabitEntryService
    {
        Task<PagedResultDto<HabitEntryDto>> GetPageAsync(string userId, DateRangePageQueryDto query);

        Task<HabitEntryDto?> GetByIdAsync(string id, string userId);

        Task<ServiceResult<HabitEntryDto>> CreateAsync(string userId, HabitEntryInputDto input);

        Task<ServiceResult<HabitEntryDto>> UpdateAsync(string id, string userId, HabitEntryInputDto input);

        Task<bool> DeleteAsync(string id, string userId);
    }
}
