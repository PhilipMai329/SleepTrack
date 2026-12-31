namespace Sleeptrack.Services
{
    /// <summary>Contrat CRUD générique.</summary>
    public interface ICrudService<TDto> where TDto : class
    {
        Task<List<TDto>> GetAllAsync();

        Task<TDto?> GetByIdAsync(string id);

        Task<TDto> CreateAsync(TDto dto);

        Task<bool> UpdateAsync(string id, TDto dto);

        Task<bool> DeleteAsync(string id);
    }
}
