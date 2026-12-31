using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions de l'équipement.</summary>
    public static class EquipmentMapping
    {
        public static EquipmentDto ToDto(this Equipment e) => new()
        {
            Id = e.Id,
            Name = e.Name,
            Description = e.Description,
            ImageUrl = e.ImageUrl,
            AffiliateUrl = e.AffiliateUrl,
            Category = e.Category,
            DisplayOrder = e.DisplayOrder
        };

        public static Equipment ToModel(this EquipmentDto dto) => new()
        {
            Id = null,
            Name = dto.Name,
            Description = dto.Description,
            ImageUrl = dto.ImageUrl,
            AffiliateUrl = dto.AffiliateUrl,
            Category = dto.Category,
            DisplayOrder = dto.DisplayOrder
        };

        public static void ApplyTo(this EquipmentDto dto, Equipment e)
        {
            e.Name = dto.Name;
            e.Description = dto.Description;
            e.ImageUrl = dto.ImageUrl;
            e.AffiliateUrl = dto.AffiliateUrl;
            e.Category = dto.Category;
            e.DisplayOrder = dto.DisplayOrder;
        }
    }
}
