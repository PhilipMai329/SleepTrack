using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des comptes.</summary>
    public static class UserMapping
    {
        public static UserDto ToDto(this User user) => new()
        {
            Id = user.Id ?? "",
            Email = user.Email,
            Role = user.Role,
            DateOfBirth = user.DateOfBirth,
            TimeZone = user.TimeZone,
            TargetSleepHours = user.TargetSleepHours,
            Goal = user.Goal,
            CreatedAt = user.CreatedAt,
            ProfileIncomplete = user.ProfileIncomplete,
            HasPassword = !string.IsNullOrEmpty(user.PasswordHash),
            GoogleLinked = user.GoogleSubject != null
        };

        public static AdminUserDto ToAdminDto(this User user, string roleLabel, DateTime utcNow) => new()
        {
            Id = user.Id ?? "",
            Email = user.Email,
            Role = user.Role,
            RoleLabel = roleLabel,
            CreatedAt = user.CreatedAt,
            IsLocked = user.IsLockedOut(utcNow)
        };

        public static void ApplyTo(this ProfileInputDto input, User user)
        {
            user.DateOfBirth = input.DateOfBirth!.Value;
            user.TimeZone = input.TimeZone.Trim();
            user.TargetSleepHours = input.TargetSleepHours!.Value;
            user.Goal = string.IsNullOrWhiteSpace(input.Goal) ? null : input.Goal.Trim();
        }
    }
}
