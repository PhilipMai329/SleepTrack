using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Models
{
    /// <summary>Équipement de la boutique.</summary>
    public class Equipment
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [Required(ErrorMessage = "Equipment_Name_Required")]
        [StringLength(200, ErrorMessage = "Equipment_Name_MaxLength")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Equipment_Description_Required")]
        public string Description { get; set; } = "";

        [Url(ErrorMessage = "Equipment_ImageUrl_Url")]
        [StringLength(500, ErrorMessage = "Equipment_ImageUrl_MaxLength")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Equipment_AffiliateUrl_Required")]
        [Url(ErrorMessage = "Equipment_AffiliateUrl_Url")]
        [StringLength(1000, ErrorMessage = "Equipment_AffiliateUrl_MaxLength")]
        public string AffiliateUrl { get; set; } = "";

        [BsonRepresentation(BsonType.String)]
        public EquipmentCategory Category { get; set; }

        [Range(0, 9999, ErrorMessage = "Equipment_DisplayOrder_Range")]
        public int DisplayOrder { get; set; } = 0;
    }
}
