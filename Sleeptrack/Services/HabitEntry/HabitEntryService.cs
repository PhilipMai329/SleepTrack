using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Gestion des habitudes.</summary>
    public class HabitEntryService : IHabitEntryService
    {
        private readonly IHabitEntryRepository _repository;
        private readonly ScoringService _scoring;
        private readonly HabitScoreService _habitScore;

        public HabitEntryService(IHabitEntryRepository repository, ScoringService scoring, HabitScoreService habitScore)
        {
            _repository = repository;
            _scoring = scoring;
            _habitScore = habitScore;
        }

        public async Task<PagedResultDto<HabitEntryDto>> GetPageAsync(string userId, DateRangePageQueryDto query)
        {
            var page = query.ToPageRequest();
            var entries = await _repository.GetPageByUserAsync(userId, query.From, query.To, page);
            return entries.ToDto(page, ToDto);
        }

        public async Task<HabitEntryDto?> GetByIdAsync(string id, string userId)
        {
            var entry = await FindOwnedAsync(id, userId);
            return entry == null ? null : ToDto(entry);
        }

        public async Task<ServiceResult<HabitEntryDto>> CreateAsync(string userId, HabitEntryInputDto input)
        {
            if (await _repository.ExistsForDateAsync(userId, input.Date!.Value))
            {
                return ServiceResult<HabitEntryDto>.Invalid(nameof(input.Date), "HabitEntry_Date_Duplicate");
            }

            var entry = input.ToModel(userId);
            try
            {
                await _repository.AddAsync(entry);
            }
            catch (DuplicateKeyException)
            {
                return ServiceResult<HabitEntryDto>.Invalid(nameof(input.Date), "HabitEntry_Date_Duplicate");
            }
            await _scoring.RecalculateAsync(userId, entry.Date);

            return ServiceResult<HabitEntryDto>.Ok(ToDto(entry));
        }

        public async Task<ServiceResult<HabitEntryDto>> UpdateAsync(string id, string userId, HabitEntryInputDto input)
        {
            var entry = await FindOwnedAsync(id, userId);
            if (entry == null)
            {
                return ServiceResult<HabitEntryDto>.NotFound();
            }

            if (await _repository.ExistsForDateAsync(userId, input.Date!.Value, entry.Id))
            {
                return ServiceResult<HabitEntryDto>.Invalid(nameof(input.Date), "HabitEntry_Date_Duplicate");
            }

            var previousDate = entry.Date;
            input.ApplyTo(entry);
            try
            {
                await _repository.UpdateAsync(entry.Id!, entry);
            }
            catch (DuplicateKeyException)
            {
                return ServiceResult<HabitEntryDto>.Invalid(nameof(input.Date), "HabitEntry_Date_Duplicate");
            }

            await _scoring.RecalculateAsync(userId, entry.Date);
            if (previousDate != entry.Date)
            {
                await _scoring.RecalculateAsync(userId, previousDate);
            }

            return ServiceResult<HabitEntryDto>.Ok(ToDto(entry));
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

        private HabitEntryDto ToDto(HabitEntry entry) => entry.ToDto(_habitScore.Calculate(entry));

        private async Task<HabitEntry?> FindOwnedAsync(string id, string userId)
        {
            var entry = await _repository.GetByIdAsync(id);
            return entry != null && entry.UserId == userId ? entry : null;
        }
    }
}
