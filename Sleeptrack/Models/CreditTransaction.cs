using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Sleeptrack.Models
{
    /// <summary>Transaction de crédits.</summary>
    public class CreditTransaction
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.String)]
        public CreditTransactionType Type { get; set; }

        public int Amount { get; set; }
        public int Balance { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }

        [BsonRepresentation(BsonType.ObjectId)]
        public string? ReferenceId { get; set; }
    }
}
