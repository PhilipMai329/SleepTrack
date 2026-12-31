using Microsoft.AspNetCore.HttpOverrides;
using Sleeptrack.Services;

namespace Sleeptrack.Startup
{
    /// <summary>Enregistrement des services métier et de leurs réglages.</summary>
    public static class ServiceRegistration
    {
        public static IServiceCollection AddSleeptrackServices(this IServiceCollection services, IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            services.AddScoped<HabitScoreService>();
            services.AddScoped<MascotService>();
            services.AddScoped<ScoringService>();
            services.AddSignalR();
            services.AddScoped<IScoreNotifier, SignalRScoreNotifier>();

            services.AddScoped<IUserService, UserService>();
            services.AddScoped<ITwoFactorService, TwoFactorService>();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IUserDataExportService, UserDataExportService>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<ISleepEntryService, SleepEntryService>();
            services.AddScoped<IHabitEntryService, HabitEntryService>();
            services.AddScoped<ISleepScoreService, SleepScoreService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<ReportPdfService>();
            services.AddScoped<IReportEmailService, ReportEmailService>();
            services.AddScoped<ICreditTransactionService, CreditTransactionService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IArticleService, ArticleService>();
            services.AddScoped<IEquipmentService, EquipmentService>();
            services.AddScoped<IFriendService, FriendService>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<IMessageNotifier, SignalRMessageNotifier>();
            services.AddScoped<ITextService, TextService>();

            services.Configure<GoogleAuthOptions>(configuration.GetSection("Google"));
            services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();

            services.Configure<PasswordResetOptions>(configuration.GetSection("PasswordReset"));
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.Configure<EmailOptions>(configuration.GetSection("Email"));
            services.PostConfigure<EmailOptions>(options =>
            {
                if (!string.IsNullOrWhiteSpace(options.PickupDirectory) && !Path.IsPathRooted(options.PickupDirectory))
                {
                    options.PickupDirectory = Path.Combine(environment.ContentRootPath, options.PickupDirectory);
                }
            });
            services.AddScoped<IEmailService, MailKitEmailService>();

            services.Configure<StripeOptions>(configuration.GetSection("Stripe"));
            services.AddScoped<IPaymentGateway, StripePaymentGateway>();

            services.Configure<GroqOptions>(configuration.GetSection("Groq"));
            services.AddHttpClient<IAiSummaryClient, GroqSummaryClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            services.AddScoped<AiSummaryService>();
            services.AddHttpClient<IAssistantClient, GroqAssistantClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            services.AddScoped<AssistantService>();
            services.AddSingleton<AssistantQuestionLimiter>();

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                foreach (var proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
                {
                    if (System.Net.IPAddress.TryParse(proxy, out var address))
                    {
                        options.KnownProxies.Add(address);
                    }
                }
            });
            return services;
        }
    }
}
