using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Service CRUD générique.</summary>
    public abstract class CrudService<TModel, TDto> : ICrudService<TDto>
        where TModel : class
        where TDto : class
    {
        private readonly IRepository<TModel> _repository;

        protected CrudService(IRepository<TModel> repository)
        {
            _repository = repository;
        }

        protected abstract TDto ToDto(TModel model);
        protected abstract TModel ToModel(TDto dto);
        protected abstract void Apply(TDto dto, TModel model);

        protected virtual void BeforeSave(TDto dto, TModel model)
        {
        }

        public async Task<List<TDto>> GetAllAsync()
        {
            var models = await _repository.GetAllAsync();
            return models.Select(ToDto).ToList();
        }

        public async Task<TDto?> GetByIdAsync(string id)
        {
            var model = await _repository.GetByIdAsync(id);
            return model is null ? null : ToDto(model);
        }

        public async Task<TDto> CreateAsync(TDto dto)
        {
            var model = ToModel(dto);
            BeforeSave(dto, model);
            await _repository.AddAsync(model);
            return ToDto(model);
        }

        public async Task<bool> UpdateAsync(string id, TDto dto)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing is null)
            {
                return false;
            }

            Apply(dto, existing);
            BeforeSave(dto, existing);
            return await _repository.UpdateAsync(id, existing);
        }

        public Task<bool> DeleteAsync(string id)
        {
            return _repository.DeleteAsync(id);
        }
    }
}
