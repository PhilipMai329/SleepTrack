using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Gestion de l'équipement.</summary>
    public class EquipmentService : CrudService<Equipment, EquipmentDto>, IEquipmentService
    {
        private readonly IEquipmentRepository _repository;

        public EquipmentService(IEquipmentRepository repository) : base(repository)
        {
            _repository = repository;
        }

        protected override EquipmentDto ToDto(Equipment model) => model.ToDto();

        protected override Equipment ToModel(EquipmentDto dto) => dto.ToModel();

        protected override void Apply(EquipmentDto dto, Equipment model) => dto.ApplyTo(model);

        public async Task<PagedResultDto<EquipmentDto>> GetPageAsync(EquipmentPageQueryDto query)
        {
            var page = query.ToPageRequest();
            return (await _repository.GetPageAsync(query.Name, page)).ToDto(page, ToDto);
        }
    }
}
