using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Sleeptrack.Models
{
    /// <summary>Message privé entre amis.</summary>
    public class Message
    {
        public const int MaxTextLength = 1000;

        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string SenderId { get; set; } = "";

        [BsonRepresentation(BsonType.ObjectId)]
        public string RecipientId { get; set; } = "";

        public string ConversationKey { get; set; } = "";

        public string Text { get; set; } = "";

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ReadAt { get; set; }

        public static string ConversationKeyFor(string userId, string otherUserId) => Friendship.PairKeyFor(userId, otherUserId);
    }
}
