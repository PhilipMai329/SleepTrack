using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Contrat d'accès à l'équipement.</summary>
    public interface IEquipmentRepository : IRepository<Equipment>
    {
        Task<PagedList<Equipment>> GetPageAsync(string? name, PageRequest page);
    }
}
