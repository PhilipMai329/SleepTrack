using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Mot de passe oublié.</summary>
    public class PasswordResetService : IPasswordResetService
    {
        private readonly IUserRepository _users;
        private readonly IPasswordResetTokenRepository _tokens;
        private readonly IEmailService _email;
        private readonly PasswordResetOptions _options;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly ILogger<PasswordResetService> _logger;

        public PasswordResetService(IUserRepository users, IPasswordResetTokenRepository tokens, IEmailService email,
            IOptions<PasswordResetOptions> options, IStringLocalizer<SharedResource> localizer,
            ILogger<PasswordResetService> logger)
        {
            _users = users;
            _tokens = tokens;
            _email = email;
            _options = options.Value;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task RequestResetAsync(string email, CancellationToken cancellationToken = default)
        {
            var user = await _users.FindByEmailAsync(email);
            if (user?.Id == null || string.IsNullOrWhiteSpace(user.Email))
            {
                return;
            }

            try
            {
                await _tokens.DeleteForUserAsync(user.Id);

                var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
                await _tokens.AddAsync(new PasswordResetToken
                {
                    UserId = user.Id,
                    TokenHash = Hash(token),
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddHours(_options.TokenLifetimeHours)
                });

                await _email.SendAsync(BuildMessage(user.Email, BuildLink(token)), cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Lien de réinitialisation non envoyé pour le compte {UserId}.", user.Id);
            }
        }

        public async Task<bool> ResetPasswordAsync(string token, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            var stored = await _tokens.ConsumeAsync(Hash(token.Trim()), DateTime.UtcNow);
            if (stored?.UserId == null)
            {
                return false;
            }

            var changed = await _users.UpdatePasswordAsync(stored.UserId, PasswordHasher.Hash(newPassword),
                Guid.NewGuid().ToString("N"));
            if (!changed)
            {
                return false;
            }

            await _tokens.DeleteForUserAsync(stored.UserId);
            await _users.UpdateLoginAttemptsAsync(stored.UserId, 0, null);
            return true;
        }

        public async Task<string?> GetEmailForTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var stored = await _tokens.FindValidAsync(Hash(token.Trim()), DateTime.UtcNow);
            return stored?.UserId == null ? null : (await _users.GetByIdAsync(stored.UserId))?.Email;
        }

        private static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

        private string BuildLink(string token)
        {
            var separator = _options.ResetUrl.Contains('?') ? "&" : "?";
            return $"{_options.ResetUrl}{separator}token={Uri.EscapeDataString(token)}";
        }

        private EmailMessage BuildMessage(string recipient, string link)
        {
            var greeting = T("PasswordReset_Email_Greeting");
            var body = T("PasswordReset_Email_Body");
            var button = T("PasswordReset_Email_Button");
            var ignore = T("PasswordReset_Email_Ignore");
            var signature = T("PasswordReset_Email_Signature");

            var text = $"{greeting}\n\n{body}\n\n{link}\n\n{ignore}\n\n{signature}\n";
            var html = $"""
                <p>{Html(greeting)}</p>
                <p>{Html(body)}</p>
                <p><a href="{Html(link)}" style="display:inline-block;padding:10px 18px;background:#7051ae;color:#ffffff;border-radius:6px;text-decoration:none">{Html(button)}</a></p>
                <p style="font-size:12px;color:#5b6670">{Html(link)}</p>
                <p>{Html(ignore)}</p>
                <p>{Html(signature)}</p>
                """;

            return new EmailMessage(recipient, T("PasswordReset_Email_Subject"), text, html);
        }

        private string T(string key) => _localizer[key].Value;

        private static string Html(string value) => WebUtility.HtmlEncode(value);
    }
}
