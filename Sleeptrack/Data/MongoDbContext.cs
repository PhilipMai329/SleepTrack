using MongoDB.Driver;
using Sleeptrack.Models;

namespace Sleeptrack.Data
{
    /// <summary>Accès aux collections MongoDB.</summary>
    public class MongoDbContext
    {
        public const string DefaultDatabaseName = "SleepTrack";

        private readonly IMongoDatabase _database;

        public MongoDbContext(IMongoClient client, string databaseName = DefaultDatabaseName)
        {
            _database = client.GetDatabase(databaseName);
        }

        public IMongoCollection<User> Users
            => _database.GetCollection<User>("users");

        public IMongoCollection<Article> Articles
            => _database.GetCollection<Article>("articles");

        public IMongoCollection<CreditTransaction> CreditTransactions
            => _database.GetCollection<CreditTransaction>("credit_transactions");

        public IMongoCollection<CreditBalance> CreditBalances
            => _database.GetCollection<CreditBalance>("credit_balances");

        public IMongoCollection<Equipment> Equipments
            => _database.GetCollection<Equipment>("equipments");

        public IMongoCollection<HabitEntry> HabitEntries
            => _database.GetCollection<HabitEntry>("habit_entries");

        public IMongoCollection<Order> Orders
            => _database.GetCollection<Order>("orders");

        public IMongoCollection<Report> Reports
            => _database.GetCollection<Report>("reports");

        public IMongoCollection<SleepEntry> SleepEntries
            => _database.GetCollection<SleepEntry>("sleep_entries");

        public IMongoCollection<SleepScore> SleepScores
            => _database.GetCollection<SleepScore>("sleep_scores");

        public IMongoCollection<Friendship> Friendships
            => _database.GetCollection<Friendship>("friendships");

        public IMongoCollection<Message> Messages
            => _database.GetCollection<Message>("messages");

        public IMongoCollection<PasswordResetToken> PasswordResetTokens
            => _database.GetCollection<PasswordResetToken>("password_reset_tokens");
    }
}
