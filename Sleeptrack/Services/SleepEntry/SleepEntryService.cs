using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Gestion des nuits.</summary>
    public class SleepEntryService : ISleepEntryService
    {
        private readonly ISleepEntryRepository _repository;
        private readonly ScoringService _scoring;

        public SleepEntryService(ISleepEntryRepository repository, ScoringService scoring)
        {
            _repository = repository;
            _scoring = scoring;
        }

        public async Task<PagedResultDto<SleepEntryDto>> GetPageAsync(string userId, DateRangePageQueryDto query)
        {
            var page = query.ToPageRequest();
            var entries = await _repository.GetPageByUserAsync(userId, query.From, query.To, page);
            return entries.ToDto(page, entry => entry.ToDto());
        }

        public async Task<SleepEntryDto?> GetByIdAsync(string id, string userId)
        {
            return (await FindOwnedAsync(id, userId))?.ToDto();
        }

        public async Task<ServiceResult<SleepEntryDto>> CreateAsync(string userId, SleepEntryInputDto input)
        {
            var errors = await ValidateAsync(userId, input, excludeId: null);
            if (errors.Count > 0)
            {
                return ServiceResult<SleepEntryDto>.Invalid(errors);
            }

            var entry = input.ToModel(userId);
            try
            {
                await _repository.AddAsync(entry);
            }
            catch (DuplicateKeyException)
            {
                return ServiceResult<SleepEntryDto>.Invalid(nameof(input.Date), "SleepEntry_Date_Duplicate");
            }
            await _scoring.RecalculateAsync(userId, entry.Date);

            return ServiceResult<SleepEntryDto>.Ok(entry.ToDto());
        }

        public async Task<ServiceResult<SleepEntryDto>> UpdateAsync(string id, string userId, SleepEntryInputDto input)
        {
            var entry = await FindOwnedAsync(id, userId);
            if (entry == null)
            {
                return ServiceResult<SleepEntryDto>.NotFound();
            }

            var errors = await ValidateAsync(userId, input, excludeId: entry.Id);
            if (errors.Count > 0)
            {
                return ServiceResult<SleepEntryDto>.Invalid(errors);
            }

            var previousDate = entry.Date;
            input.ApplyTo(entry);
            try
            {
                await _repository.UpdateAsync(entry.Id!, entry);
            }
            catch (DuplicateKeyException)
            {
                return ServiceResult<SleepEntryDto>.Invalid(nameof(input.Date), "SleepEntry_Date_Duplicate");
            }

            await _scoring.RecalculateAsync(userId, entry.Date);
            if (previousDate != entry.Date)
            {
                await _scoring.RecalculateAsync(userId, previousDate);
            }

            return ServiceResult<SleepEntryDto>.Ok(entry.ToDto());
        }

        public async Task<bool> DeleteAsync(string id, string userId)
        {
            var entry = await FindOwnedAsync(id, userId);
            if (entry == null || !await _repository.DeleteAsync(entry.Id!))
            {
                return false;
            }

            await _scoring.RecalculateAsync(userId, entry.Date);
            return true;
        }

        private async Task<SleepEntry?> FindOwnedAsync(string id, string userId)
        {
            var entry = await _repository.GetByIdAsync(id);
            return entry != null && entry.UserId == userId ? entry : null;
        }

        private async Task<List<ServiceError>> ValidateAsync(string userId, SleepEntryInputDto input, string? excludeId)
        {
            var errors = new List<ServiceError>();

            if (input.BedTime!.Value >= input.WakeTime!.Value)
            {
                errors.Add(new ServiceError(nameof(input.WakeTime), "SleepEntry_WakeTime_AfterBedTime"));
            }

            if (await _repository.ExistsForDateAsync(userId, input.Date!.Value, excludeId))
            {
                errors.Add(new ServiceError(nameof(input.Date), "SleepEntry_Date_Duplicate"));
            }

            return errors;
        }
    }
}
