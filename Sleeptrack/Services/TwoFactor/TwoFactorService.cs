using System.Security.Cryptography;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Double authentification.</summary>
    public class TwoFactorService : ITwoFactorService
    {
        public const int RecoveryCodeCount = 10;
        public const string Issuer = "SleepTrack";
        private static readonly TimeSpan TrustedDeviceLifetime = TimeSpan.FromDays(30);
        private const string RecoveryAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        private readonly IUserRepository _users;
        private readonly ITokenService _tokens;

        public TwoFactorService(IUserRepository users, ITokenService tokens)
        {
            _users = users;
            _tokens = tokens;
        }

        public async Task<TwoFactorStatusDto?> GetStatusAsync(string userId)
        {
            var user = await _users.GetByIdAsync(userId);
            return user == null ? null : ToStatus(user.TwoFactor ?? new TwoFactorSettings());
        }

        public async Task<ServiceResult<TwoFactorSetupDto>> BeginSetupAsync(string userId)
        {
            var user = await _users.GetByIdAsync(userId);
            if (user == null)
            {
                return ServiceResult<TwoFactorSetupDto>.NotFound();
            }

            var settings = user.TwoFactor ?? new TwoFactorSettings();
            if (settings.Enabled)
            {
                return ServiceResult<TwoFactorSetupDto>.Invalid([new ServiceError("Code", "TwoFactor_Error_AlreadyEnabled")]);
            }

            if (string.IsNullOrEmpty(settings.PendingSecret))
            {
                settings.PendingSecret = Totp.GenerateSecret();
                await _users.UpdateTwoFactorAsync(userId, settings);
            }
            return ServiceResult<TwoFactorSetupDto>.Ok(new TwoFactorSetupDto
            {
                SharedKey = Totp.FormatKey(settings.PendingSecret),
                AuthenticatorUri = Totp.AuthenticatorUri(Issuer, user.Email, settings.PendingSecret)
            });
        }

        public async Task<ServiceResult<RecoveryCodesDto>> EnableAsync(string userId, string code)
        {
            var user = await _users.GetByIdAsync(userId);
            if (user == null)
            {
                return ServiceResult<RecoveryCodesDto>.NotFound();
            }

            var settings = user.TwoFactor ?? new TwoFactorSettings();
            if (settings.Enabled)
            {
                return ServiceResult<RecoveryCodesDto>.Invalid([new ServiceError("Code", "TwoFactor_Error_AlreadyEnabled")]);
            }

            var step = settings.PendingSecret == null ? null : Totp.Verify(settings.PendingSecret, code, DateTime.UtcNow, 0);
            if (step == null)
            {
                return ServiceResult<RecoveryCodesDto>.Invalid([new ServiceError("Code", "TwoFactor_Error_Code")]);
            }

            var codes = NewRecoveryCodes();
            var enabled = new TwoFactorSettings
            {
                Enabled = true,
                EnabledAt = DateTime.UtcNow,
                Secret = settings.PendingSecret,
                LastUsedTimeStep = step.Value,
                RecoveryCodeHashes = codes.Select(HashRecoveryCode).ToList()
            };
            await _users.UpdateTwoFactorAsync(userId, enabled);
            return ServiceResult<RecoveryCodesDto>.Ok(new RecoveryCodesDto { RecoveryCodes = codes });
        }

        public async Task<ServiceResult<RecoveryCodesDto>> RegenerateRecoveryCodesAsync(string userId, string password)
        {
            var (user, error) = await CheckPasswordAsync(userId, password);
            if (user == null)
            {
                return error == null ? ServiceResult<RecoveryCodesDto>.NotFound() : ServiceResult<RecoveryCodesDto>.Invalid([error]);
            }

            var settings = user.TwoFactor ?? new TwoFactorSettings();
            if (!settings.Enabled)
            {
                return ServiceResult<RecoveryCodesDto>.Invalid([new ServiceError("Password", "TwoFactor_Error_NotEnabled")]);
            }

            var codes = NewRecoveryCodes();
            settings.RecoveryCodeHashes = codes.Select(HashRecoveryCode).ToList();
            await _users.UpdateTwoFactorAsync(userId, settings);
            return ServiceResult<RecoveryCodesDto>.Ok(new RecoveryCodesDto { RecoveryCodes = codes });
        }

        public async Task<ServiceResult<TwoFactorStatusDto>> DisableAsync(string userId, string password)
        {
            var (user, error) = await CheckPasswordAsync(userId, password);
            if (user == null)
            {
                return error == null ? ServiceResult<TwoFactorStatusDto>.NotFound() : ServiceResult<TwoFactorStatusDto>.Invalid([error]);
            }

            var cleared = new TwoFactorSettings();
            await _users.UpdateTwoFactorAsync(userId, cleared);
            return ServiceResult<TwoFactorStatusDto>.Ok(ToStatus(cleared));
        }

        public async Task<LoginResult> VerifyLoginAsync(TwoFactorLoginInputDto input)
        {
            var now = DateTime.UtcNow;
            var user = await _users.FindByEmailAsync(input.Email);
            var settings = user?.TwoFactor;
            if (user == null || user.IsLockedOut(now) || settings == null || !settings.Enabled
                || settings.ChallengeExpiresAt <= now || !LoginAttempts.SameHash(settings.ChallengeHash, input.TwoFactorToken))
            {
                return new LoginResult(LoginStatus.Expired);
            }

            if (LoginAttempts.IsBlocked(user, now))
            {
                return new LoginResult(LoginStatus.Blocked, BlockedUntil: user.LoginBlockedUntil);
            }

            var accepted = false;
            if (!string.IsNullOrWhiteSpace(input.RecoveryCode))
            {
                var hash = HashRecoveryCode(input.RecoveryCode);
                accepted = settings.RecoveryCodeHashes.Remove(hash);
            }
            else
            {
                var step = Totp.Verify(settings.Secret!, input.Code, now, settings.LastUsedTimeStep);
                if (step != null)
                {
                    settings.LastUsedTimeStep = step.Value;
                    accepted = true;
                }
            }

            if (!accepted)
            {
                return await LoginAttempts.RecordFailureAsync(_users, user, now);
            }

            await LoginAttempts.ResetAsync(_users, user);
            settings.ChallengeHash = null;
            settings.ChallengeExpiresAt = null;
            settings.TrustedDevices.RemoveAll(device => device.ExpiresAt <= now);

            string? deviceToken = null;
            if (input.RememberDevice)
            {
                deviceToken = LoginAttempts.NewToken();
                settings.TrustedDevices.Add(new TrustedDevice { Hash = LoginAttempts.Hash(deviceToken), ExpiresAt = now.Add(TrustedDeviceLifetime) });
            }

            await _users.UpdateTwoFactorAsync(user.Id!, settings);
            var token = _tokens.CreateToken(user);
            return new LoginResult(LoginStatus.Ok, new AuthResponseDto
            {
                Token = token.Token,
                ExpiresAt = token.ExpiresAt,
                User = user.ToDto(),
                DeviceToken = deviceToken
            });
        }

        private async Task<(User? User, ServiceError? Error)> CheckPasswordAsync(string userId, string password)
        {
            var user = await _users.GetByIdAsync(userId);
            if (user == null)
            {
                return (null, null);
            }

            return PasswordHasher.Verify(password, user.PasswordHash)
                ? (user, null)
                : (null, new ServiceError("Password", "Profile_Password_Error_Current"));
        }

        private static TwoFactorStatusDto ToStatus(TwoFactorSettings settings) => new()
        {
            Enabled = settings.Enabled,
            EnabledAt = settings.EnabledAt,
            RecoveryCodesLeft = settings.Enabled ? settings.RecoveryCodeHashes.Count : 0,
            RecoveryCodesTotal = RecoveryCodeCount
        };

        private static List<string> NewRecoveryCodes() => Enumerable.Range(0, RecoveryCodeCount).Select(_ =>
        {
            var chars = Enumerable.Range(0, 8).Select(_ => RecoveryAlphabet[RandomNumberGenerator.GetInt32(RecoveryAlphabet.Length)]).ToArray();
            return new string(chars, 0, 4) + "-" + new string(chars, 4, 4);
        }).ToList();

        private static string HashRecoveryCode(string code) =>
            LoginAttempts.Hash(new string(code.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant());
    }
}
