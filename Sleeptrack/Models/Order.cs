using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Commande de crédits.</summary>
    public class Order
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [StringLength(255, ErrorMessage = "Order_StripeSessionId_MaxLength")]
        public string StripeSessionId { get; set; } = "";

        [BsonRepresentation(BsonType.Decimal128)]
        public decimal AmountUsd { get; set; }

        [BsonRepresentation(BsonType.String)]
        public OrderStatus Status { get; set; }

        public int CreditsGranted { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonRepresentation(BsonType.ObjectId)]
        public string? UserId { get; set; }
    }
}
