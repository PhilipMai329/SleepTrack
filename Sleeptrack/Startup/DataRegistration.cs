using MongoDB.Driver;
using Sleeptrack.Data;
using Sleeptrack.Repositories;

namespace Sleeptrack.Startup
{
    /// <summary>Enregistrement de MongoDB, des repositories et des données initiales.</summary>
    public static class DataRegistration
    {
        public static IServiceCollection AddSleeptrackData(this IServiceCollection services, IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            var connectionString = configuration.GetConnectionString("Mongo")
                ?? configuration.GetConnectionString("MongoDb")
                ?? "mongodb://localhost:27017/";
            var databaseName = configuration["Mongo:Database"] ?? MongoDbContext.DefaultDatabaseName;
            services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
            services.AddSingleton(sp => new MongoDbContext(sp.GetRequiredService<IMongoClient>(), databaseName));

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IArticleRepository, ArticleRepository>();
            services.AddScoped<ICreditTransactionRepository, CreditTransactionRepository>();
            services.AddScoped<IEquipmentRepository, EquipmentRepository>();
            services.AddScoped<IHabitEntryRepository, HabitEntryRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            services.AddSingleton<IReportFileRepository>(_ => new ReportFileRepository(Path.Combine(
                environment.ContentRootPath,
                configuration["Reports:PdfDirectory"] ?? Path.Combine("App_Data", "reports"))));
            services.AddScoped<ISleepEntryRepository, SleepEntryRepository>();
            services.AddScoped<ISleepScoreRepository, SleepScoreRepository>();
            services.AddScoped<IAdminUserRepository, AdminUserRepository>();
            services.AddScoped<IUserDataRepository, UserDataRepository>();
            services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
            services.AddScoped<IAccountRepository, AccountRepository>();
            services.AddScoped<IFriendshipRepository, FriendshipRepository>();
            services.AddScoped<IMessageRepository, MessageRepository>();
            services.AddScoped<IAssistantDocumentationRepository, AssistantDocumentationRepository>();

            services.AddScoped<IIndexedRepository, UserRepository>();
            services.AddScoped<IIndexedRepository, SleepEntryRepository>();
            services.AddScoped<IIndexedRepository, HabitEntryRepository>();
            services.AddScoped<IIndexedRepository, SleepScoreRepository>();
            services.AddScoped<IIndexedRepository, OrderRepository>();
            services.AddScoped<IIndexedRepository, PasswordResetTokenRepository>();
            services.AddScoped<IIndexedRepository, CreditTransactionRepository>();
            services.AddScoped<IIndexedRepository, ArticleRepository>();
            services.AddScoped<IIndexedRepository, ReportRepository>();
            services.AddScoped<IIndexedRepository, EquipmentRepository>();
            services.AddScoped<IIndexedRepository, FriendshipRepository>();
            services.AddScoped<IIndexedRepository, MessageRepository>();
            services.AddScoped<MongoIndexInitializer>();

            services.AddScoped<DatabaseSeeder>();
            services.AddScoped<DemoAccountSeeder>();
            services.AddScoped<AdminAccountSeeder>();
            return services;
        }
    }
}
