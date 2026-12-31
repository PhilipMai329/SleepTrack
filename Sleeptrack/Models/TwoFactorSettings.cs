using MongoDB.Bson.Serialization.Attributes;

namespace Sleeptrack.Models
{
    /// <summary>Réglages de double authentification d'un compte.</summary>
    public class TwoFactorSettings
    {
        public bool Enabled { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? EnabledAt { get; set; }

        public string? Secret { get; set; }

        public string? PendingSecret { get; set; }

        public long LastUsedTimeStep { get; set; }

        public List<string> RecoveryCodeHashes { get; set; } = [];

        public string? ChallengeHash { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ChallengeExpiresAt { get; set; }

        public List<TrustedDevice> TrustedDevices { get; set; } = [];
    }

    public class TrustedDevice
    {
        public string Hash { get; set; } = "";

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime ExpiresAt { get; set; }
    }
}
