using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion des nuits.</summary>
    public interface ISleepEntryService
    {
        Task<PagedResultDto<SleepEntryDto>> GetPageAsync(string userId, DateRangePageQueryDto query);

        Task<SleepEntryDto?> GetByIdAsync(string id, string userId);

        Task<ServiceResult<SleepEntryDto>> CreateAsync(string userId, SleepEntryInputDto input);

        Task<ServiceResult<SleepEntryDto>> UpdateAsync(string id, string userId, SleepEntryInputDto input);

        Task<bool> DeleteAsync(string id, string userId);
    }
}
