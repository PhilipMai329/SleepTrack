using Sleeptrack.Repositories;

namespace Sleeptrack.Data
{
    /// <summary>Crée les index MongoDB au démarrage.</summary>
    public class MongoIndexInitializer
    {
        private readonly IEnumerable<IIndexedRepository> _repositories;
        private readonly ILogger<MongoIndexInitializer> _logger;

        public MongoIndexInitializer(IEnumerable<IIndexedRepository> repositories, ILogger<MongoIndexInitializer> logger)
        {
            _repositories = repositories;
            _logger = logger;
        }

        public async Task EnsureIndexesAsync()
        {
            foreach (var repository in _repositories)
            {
                try
                {
                    await repository.EnsureIndexesAsync();
                }
                catch (DuplicateKeyException exception)
                {
                    _logger.LogError(exception,
                        "{Message} Supprimez les doublons, ou repartez d'une base vide (docker compose down --volumes).",
                        exception.Message);
                }
            }
        }
    }
}
