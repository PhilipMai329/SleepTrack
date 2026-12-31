using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.OpenApi;
using Sleeptrack.Resources;

namespace Sleeptrack.Startup
{
    /// <summary>Contrôleurs, traductions et Swagger.</summary>
    public static class ApiRegistration
    {
        private static readonly string[] Languages = ["fr", "en", "es"];

        public static IServiceCollection AddSleeptrackApi(this IServiceCollection services)
        {
            services.AddLocalization();
            services.Configure<RequestLocalizationOptions>(options =>
            {
                options.SetDefaultCulture("fr")
                    .AddSupportedCultures(Languages)
                    .AddSupportedUICultures(Languages);
                options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
            });

            services
                .AddControllers()
                .AddDataAnnotationsLocalization(options =>
                {
                    options.DataAnnotationLocalizerProvider = (type, factory) => factory.Create(typeof(SharedResource));
                })
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            services.AddOptions<MvcOptions>()
                .Configure<IStringLocalizer<SharedResource>>((options, localizer) =>
                {
                    var messages = options.ModelBindingMessageProvider;
                    messages.SetValueMustNotBeNullAccessor(value => localizer["ModelBinding_ValueIsInvalid", value].Value);
                    messages.SetValueIsInvalidAccessor(value => localizer["ModelBinding_ValueIsInvalid", value].Value);
                    messages.SetAttemptedValueIsInvalidAccessor((value, field) => localizer["ModelBinding_AttemptedValueIsInvalid", value, field].Value);
                    messages.SetUnknownValueIsInvalidAccessor(field => localizer["ModelBinding_UnknownValueIsInvalid", field].Value);
                    messages.SetValueMustBeANumberAccessor(field => localizer["ModelBinding_ValueMustBeANumber", field].Value);
                });

            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Sleeptrack API",
                    Version = "v1",
                    Description = "API REST de SleepTrack pour les interfaces React. "
                        + "1. POST /api/auth/register ou /api/auth/login ; "
                        + "2. copier le jeton dans « Authorize » ; "
                        + "3. appeler les routes. Sans jeton : 401 ; routes /api/admin et modification du catalogue "
                        + "réservées au rôle Administrateur : 403 pour un utilisateur. "
                        + "Langue des messages : en-tête Accept-Language (fr, en, es)."
                });
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Jeton renvoyé par /api/auth/login (sans le mot « Bearer »)."
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });

                var xmlFile = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
                if (File.Exists(xmlFile))
                {
                    options.IncludeXmlComments(xmlFile);
                }
            });
            return services;
        }
    }
}
