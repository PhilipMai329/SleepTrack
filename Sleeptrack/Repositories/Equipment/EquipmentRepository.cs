using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Models;

namespace Sleeptrack.Repositories
{
    /// <summary>Accès à l'équipement.</summary>
    public class EquipmentRepository : MongoRepository<Equipment>, IEquipmentRepository, IIndexedRepository
    {
        public EquipmentRepository(MongoDbContext context) : base(context.Equipments)
        {
        }

        public Task EnsureIndexesAsync()
        {
            return CreateIndexAsync(Builders<Equipment>.IndexKeys.Ascending(item => item.DisplayOrder).Ascending(item => item.Name),
                "ix_equipment_display_order_name");
        }

        public Task<PagedList<Equipment>> GetPageAsync(string? name, PageRequest page)
        {
            var filter = string.IsNullOrWhiteSpace(name)
                ? Builders<Equipment>.Filter.Empty
                : Builders<Equipment>.Filter.Regex(item => item.Name, MongoPaging.Contains(name));
            var sort = Builders<Equipment>.Sort.Ascending(item => item.DisplayOrder).Ascending(item => item.Name);

            return FindPageAsync(filter, sort, page);
        }
    }
}
