using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sleeptrack.Repositories;
using Sleeptrack.Services;

namespace Sleeptrack.Tests.Infrastructure;

/// <summary>API de test en mémoire.</summary>
public sealed class SleeptrackApiFactory : WebApplicationFactory<Program>
{
    private readonly string _pdfDirectory =
        Path.Combine(Path.GetTempPath(), "sleeptrack-api-tests-" + Guid.NewGuid().ToString("N"));

    public InMemoryStore Store { get; } = new();
    public FakeAiSummaryClient AiSummary { get; } = new();
    public FakeAssistantClient Assistant { get; } = new();
    public FakeGoogleTokenValidator Google { get; } = new();

    public FakeEmailService Emails { get; } = new();

    public string PdfDirectory => _pdfDirectory;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting("Seed:Enabled", "false");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUserRepository>();
            services.RemoveAll<ISleepEntryRepository>();
            services.RemoveAll<IHabitEntryRepository>();
            services.RemoveAll<ISleepScoreRepository>();
            services.RemoveAll<ICreditTransactionRepository>();
            services.RemoveAll<IReportRepository>();
            services.RemoveAll<IOrderRepository>();
            services.RemoveAll<IReportFileRepository>();
            services.RemoveAll<IArticleRepository>();
            services.RemoveAll<IIndexedRepository>();
            services.RemoveAll<IEquipmentRepository>();
            services.RemoveAll<IAdminUserRepository>();
            services.RemoveAll<IUserDataRepository>();
            services.RemoveAll<IPaymentGateway>();
            services.RemoveAll<IPasswordResetTokenRepository>();
            services.RemoveAll<IAccountRepository>();
            services.RemoveAll<IFriendshipRepository>();
            services.RemoveAll<IMessageRepository>();
            services.RemoveAll<IEmailService>();

            services.AddSingleton(Store);
            services.AddScoped<IUserRepository, InMemoryUserRepository>();
            services.AddScoped<ISleepEntryRepository, InMemorySleepEntryRepository>();
            services.AddScoped<IHabitEntryRepository, InMemoryHabitEntryRepository>();
            services.AddScoped<ISleepScoreRepository, InMemorySleepScoreRepository>();
            services.AddScoped<ICreditTransactionRepository, InMemoryCreditTransactionRepository>();
            services.AddScoped<IReportRepository, InMemoryReportRepository>();
            services.AddScoped<IOrderRepository, InMemoryOrderRepository>();
            services.AddScoped<IArticleRepository, InMemoryArticleRepository>();
            services.AddScoped<IEquipmentRepository, InMemoryEquipmentRepository>();
            services.AddScoped<IAdminUserRepository, InMemoryAdminUserRepository>();
            services.AddScoped<IUserDataRepository, InMemoryUserDataRepository>();
            services.AddSingleton<IPaymentGateway, FakePaymentGateway>();
            services.AddScoped<IPasswordResetTokenRepository, InMemoryPasswordResetTokenRepository>();
            services.AddScoped<IAccountRepository, InMemoryAccountRepository>();
            services.AddScoped<IFriendshipRepository, InMemoryFriendshipRepository>();
            services.AddScoped<IMessageRepository, InMemoryMessageRepository>();
            services.AddSingleton<IEmailService>(Emails);
            services.AddSingleton<IReportFileRepository>(new ReportFileRepository(_pdfDirectory));
            services.RemoveAll<IAiSummaryClient>();
            services.AddSingleton<IAiSummaryClient>(AiSummary);
            services.RemoveAll<IAssistantClient>();
            services.AddSingleton<IAssistantClient>(Assistant);
            services.RemoveAll<IGoogleTokenValidator>();
            services.AddSingleton<IGoogleTokenValidator>(Google);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            if (Directory.Exists(_pdfDirectory))
            {
                Directory.Delete(_pdfDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}
