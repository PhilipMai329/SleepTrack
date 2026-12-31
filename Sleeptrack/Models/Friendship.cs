using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Sleeptrack.Models
{
    /// <summary>Amitié entre deux comptes.</summary>
    public class Friendship
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string RequesterId { get; set; } = "";

        [BsonRepresentation(BsonType.ObjectId)]
        public string RecipientId { get; set; } = "";

        public string PairKey { get; set; } = "";

        [BsonRepresentation(BsonType.String)]
        public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? AcceptedAt { get; set; }

        public static string PairKeyFor(string userId, string otherUserId) =>
            string.CompareOrdinal(userId, otherUserId) < 0 ? $"{userId}:{otherUserId}" : $"{otherUserId}:{userId}";

        public string OtherUserId(string userId) => RequesterId == userId ? RecipientId : RequesterId;
    }
}
