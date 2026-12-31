using Sleeptrack.Data;
using Sleeptrack.Services;

namespace Sleeptrack.Startup
{
    /// <summary>Vérifications, index et données initiales au démarrage.</summary>
    public static class StartupTasks
    {
        public static async Task InitializeAsync(this WebApplication app, bool jwtKeyGenerated)
        {
            foreach (var problem in ProductionConfigurationCheck.FindProblems(app.Configuration, app.Environment))
            {
                app.Logger.LogWarning("Configuration : {Problem}", problem);
            }

            if (jwtKeyGenerated)
            {
                app.Logger.LogWarning("Jwt:Key n'est pas configurée : une clé temporaire est utilisée et les jetons deviennent invalides au redémarrage.");
            }

            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            await services.GetRequiredService<MongoIndexInitializer>().EnsureIndexesAsync();
            if (app.Configuration.GetValue("Seed:Enabled", app.Environment.IsDevelopment()))
            {
                await services.GetRequiredService<DatabaseSeeder>().SeedAsync();
                await services.GetRequiredService<DemoAccountSeeder>().SeedAsync();
            }

            await services.GetRequiredService<AdminAccountSeeder>().SeedAsync();
        }
    }
}
