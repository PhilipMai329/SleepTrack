using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Compte utilisateur.</summary>
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;

        public string? GoogleSubject { get; set; }

        public bool ProfileIncomplete { get; set; }

        public string Role { get; set; } = Roles.Utilisateur;

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? LockoutEnd { get; set; }

        public bool IsLockedOut(DateTime utcNow) => LockoutEnd > utcNow;

        public int FailedLoginCount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? LoginBlockedUntil { get; set; }

        public TwoFactorSettings TwoFactor { get; set; } = new();

        public string SecurityStamp { get; set; } = "";

        public DateOnly DateOfBirth { get; set; }

        [Required(ErrorMessage = "User_TimeZone_Required")]
        [StringLength(64, ErrorMessage = "User_TimeZone_Required")]
        public string TimeZone { get; set; } = "America/Toronto";

        [Range(3.0, 14.0, ErrorMessage = "User_TargetSleepHours_Range")]
        public decimal TargetSleepHours { get; set; }

        [StringLength(500, ErrorMessage = "User_Goal_MaxLength")]
        public string? Goal { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
