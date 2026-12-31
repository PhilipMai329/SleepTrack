using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sleeptrack.Resources;
using Sleeptrack.Services;

namespace Sleeptrack.Startup
{
    /// <summary>Authentification JWT et autorisation par défaut.</summary>
    public static class AuthenticationRegistration
    {
        public static IServiceCollection AddSleeptrackAuthentication(this IServiceCollection services,
            IConfiguration configuration, out bool jwtKeyGenerated)
        {
            var jwtOptions = CreateJwtOptions(configuration.GetSection("Jwt"), out jwtKeyGenerated);
            services.AddSingleton(jwtOptions);
            services.AddSingleton<ITokenService, JwtTokenService>();

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = jwtOptions.SigningKey,
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromMinutes(1),
                        NameClaimType = JwtRegisteredClaimNames.Email,
                        RoleClaimType = SleeptrackClaims.Role
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = ReadHubToken,
                        OnTokenValidated = RefreshRoleAsync,
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            context.Response.Headers.WWWAuthenticate = JwtBearerDefaults.AuthenticationScheme;
                            var messageKey = context.AuthenticateFailure is SecurityTokenExpiredException
                                ? "Auth_TokenExpired"
                                : "Auth_Unauthorized";
                            await WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized, messageKey);
                        },
                        OnForbidden = context =>
                            WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden, "Auth_Forbidden")
                    };
                });

            services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .Build();
            });
            return services;
        }

        private static JwtOptions CreateJwtOptions(IConfigurationSection section, out bool keyGenerated)
        {
            var configuredKey = section["Key"];
            keyGenerated = string.IsNullOrWhiteSpace(configuredKey);
            var keyBytes = keyGenerated ? RandomNumberGenerator.GetBytes(64) : Encoding.UTF8.GetBytes(configuredKey!);
            if (keyBytes.Length < 32)
            {
                throw new InvalidOperationException("Jwt:Key doit contenir au moins 32 caractères.");
            }

            return new JwtOptions
            {
                Issuer = section["Issuer"] ?? "Sleeptrack",
                Audience = section["Audience"] ?? "Sleeptrack",
                LifetimeMinutes = section.GetValue("LifetimeMinutes", 480),
                SigningKey = new SymmetricSecurityKey(keyBytes)
            };
        }

        private static Task ReadHubToken(MessageReceivedContext context)
        {
            var accessToken = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }

        private static async Task RefreshRoleAsync(TokenValidatedContext context)
        {
            var identity = context.Principal?.Identity as ClaimsIdentity;
            var userId = identity?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var stamp = identity?.FindFirst(SleeptrackClaims.SecurityStamp)?.Value ?? "";
            var role = userId == null
                ? null
                : await context.HttpContext.RequestServices.GetRequiredService<IUserService>().GetRoleAsync(userId, stamp);
            if (identity == null || role == null)
            {
                context.Fail("Compte introuvable.");
                return;
            }

            foreach (var claim in identity.FindAll(SleeptrackClaims.Role).ToList())
            {
                identity.RemoveClaim(claim);
            }

            identity.AddClaim(new Claim(SleeptrackClaims.Role, role));
        }

        private static Task WriteProblemAsync(HttpContext httpContext, int statusCode, string messageKey)
        {
            var localizer = httpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = localizer[messageKey].Value,
                Type = statusCode == StatusCodes.Status401Unauthorized
                    ? "https://tools.ietf.org/html/rfc9110#section-15.5.2"
                    : "https://tools.ietf.org/html/rfc9110#section-15.5.4"
            };
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            httpContext.Response.StatusCode = statusCode;
            return httpContext.Response.WriteAsJsonAsync(problem, (JsonSerializerOptions?)null, "application/problem+json");
        }
    }
}
