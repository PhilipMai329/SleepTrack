using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Sleeptrack.Models
{
    /// <summary>Solde de crédits d'un utilisateur.</summary>
    public class CreditBalance
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UserId { get; set; } = "";

        public int Balance { get; set; }
    }
}
