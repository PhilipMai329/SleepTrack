using MongoDB.Bson;
using MongoDB.Driver;

namespace Sleeptrack.Repositories
{
    /// <summary>Repository MongoDB générique.</summary>
    public abstract class MongoRepository<T> : IRepository<T> where T : class
    {
        protected IMongoCollection<T> Collection { get; }

        protected MongoRepository(IMongoCollection<T> collection)
        {
            Collection = collection;
        }

        public async Task<List<T>> GetAllAsync()
        {
            return await Collection.Find(FilterDefinition<T>.Empty).ToListAsync();
        }

        public async Task<T?> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out var objectId))
            {
                return null;
            }

            return await Collection.Find(ById(objectId)).FirstOrDefaultAsync();
        }

        public async Task AddAsync(T entity)
        {
            try
            {
                await Collection.InsertOneAsync(entity);
            }
            catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                throw new DuplicateKeyException($"{typeof(T).Name} : un document avec la même clé unique existe déjà.", exception);
            }
        }

        public async Task<bool> UpdateAsync(string id, T entity)
        {
            if (!ObjectId.TryParse(id, out var objectId))
            {
                return false;
            }

            try
            {
                var result = await Collection.ReplaceOneAsync(ById(objectId), entity);
                return result.MatchedCount > 0;
            }
            catch (MongoWriteException exception) when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                throw new DuplicateKeyException($"{typeof(T).Name} : un document avec la même clé unique existe déjà.", exception);
            }
        }

        public async Task<bool> DeleteAsync(string id)
        {
            if (!ObjectId.TryParse(id, out var objectId))
            {
                return false;
            }

            var result = await Collection.DeleteOneAsync(ById(objectId));
            return result.DeletedCount > 0;
        }

        protected async Task CreateUniqueIndexAsync(IndexKeysDefinition<T> keys, string name)
        {
            try
            {
                await Collection.Indexes.CreateOneAsync(
                    new CreateIndexModel<T>(keys, new CreateIndexOptions { Unique = true, Name = name }));
            }
            catch (MongoCommandException exception) when (exception.Code == 11000)
            {
                throw new DuplicateKeyException(
                    $"Index {name} impossible : la collection contient déjà des doublons.", exception);
            }
        }

        protected Task CreateIndexAsync(IndexKeysDefinition<T> keys, string name)
        {
            return Collection.Indexes.CreateOneAsync(new CreateIndexModel<T>(keys, new CreateIndexOptions { Name = name }));
        }

        protected Task<PagedList<T>> FindPageAsync(FilterDefinition<T> filter, SortDefinition<T> sort, PageRequest page)
        {
            return Collection.FindPageAsync(filter, sort, page);
        }

        private static FilterDefinition<T> ById(ObjectId objectId)
        {
            return Builders<T>.Filter.Eq("_id", objectId);
        }
    }
}
