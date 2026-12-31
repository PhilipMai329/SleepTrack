using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion de l'équipement.</summary>
    public interface IEquipmentService : ICrudService<EquipmentDto>
    {
        Task<PagedResultDto<EquipmentDto>> GetPageAsync(EquipmentPageQueryDto query);
    }
}
