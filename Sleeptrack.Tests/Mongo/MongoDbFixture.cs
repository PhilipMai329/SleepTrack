using MongoDB.Driver;
using Sleeptrack.Data;
using Testcontainers.MongoDb;

namespace Sleeptrack.Tests.Mongo;

/// <summary>MongoDB de test dans Docker.</summary>
public sealed class MongoDbFixture : IAsyncLifetime
{
    private readonly string? _connectionString = Environment.GetEnvironmentVariable("MONGODB_TEST_CONNECTION");
    private MongoDbContainer? _container;

    public IMongoClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(_connectionString))
        {
            Client = new MongoClient(_connectionString);
            return;
        }

        _container = new MongoDbBuilder("mongo:8.0").Build();
        await _container.StartAsync();
        Client = new MongoClient(_container.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    public MongoDbContext NewContext() => new(Client, "tests_" + Guid.NewGuid().ToString("N"));
}

[CollectionDefinition(Name)]
public sealed class MongoDbCollection : ICollectionFixture<MongoDbFixture>
{
    public const string Name = "MongoDB";
}
