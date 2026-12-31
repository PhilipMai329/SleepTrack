using System.ComponentModel.DataAnnotations;
using Sleeptrack.Models;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO d'un équipement.</summary>
    public class EquipmentDto
    {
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

        public EquipmentCategory Category { get; set; }

        [Range(0, 9999, ErrorMessage = "Equipment_DisplayOrder_Range")]
        public int DisplayOrder { get; set; } = 0;
    }
}
