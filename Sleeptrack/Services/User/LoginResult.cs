using System.Security.Cryptography;
using System.Text;
using Sleeptrack.Dtos;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    public enum LoginStatus
    {
        Ok,
        Failed,
        Blocked,
        TwoFactorRequired,
        Expired
    }

    /// <summary>Résultat d'une connexion.</summary>
    public sealed record LoginResult(LoginStatus Status, AuthResponseDto? Response = null,
        int? RemainingAttempts = null, DateTime? BlockedUntil = null);

    public static class LoginAttempts
    {
        public const int MaxFailures = 5;
        public static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(5);

        public static bool IsBlocked(User user, DateTime utcNow) => user.LoginBlockedUntil > utcNow;

        public static async Task<LoginResult> RecordFailureAsync(IUserRepository users, User user, DateTime utcNow)
        {
            var failures = (user.LoginBlockedUntil != null && user.LoginBlockedUntil <= utcNow ? 0 : user.FailedLoginCount) + 1;
            if (failures >= MaxFailures)
            {
                var until = utcNow.Add(BlockDuration);
                await users.UpdateLoginAttemptsAsync(user.Id!, 0, until);
                return new LoginResult(LoginStatus.Blocked, BlockedUntil: until);
            }

            await users.UpdateLoginAttemptsAsync(user.Id!, failures, null);
            return new LoginResult(LoginStatus.Failed, RemainingAttempts: MaxFailures - failures);
        }

        public static Task ResetAsync(IUserRepository users, User user) =>
            user.FailedLoginCount != 0 || user.LoginBlockedUntil != null
                ? users.UpdateLoginAttemptsAsync(user.Id!, 0, null)
                : Task.CompletedTask;

        public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static string Hash(string value) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

        public static bool SameHash(string? expectedHash, string value) =>
            expectedHash != null && CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expectedHash), Encoding.ASCII.GetBytes(Hash(value)));
    }
}
