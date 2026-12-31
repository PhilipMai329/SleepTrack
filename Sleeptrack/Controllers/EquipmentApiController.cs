using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Models;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes de l'équipement.</summary>
    [Route("api/equipment")]
    public class EquipmentApiController : ApiControllerBase
    {
        private readonly IEquipmentService _service;

        public EquipmentApiController(IEquipmentService service) => _service = service;

        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PagedResultDto<EquipmentDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<EquipmentDto>>> GetAll([FromQuery] EquipmentPageQueryDto query)
        {
            return Ok(await _service.GetPageAsync(query));
        }

        [HttpGet("~/api/admin/equipment")]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(PagedResultDto<EquipmentDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedResultDto<EquipmentDto>>> GetAllForAdmin([FromQuery] EquipmentPageQueryDto query)
        {
            return Ok(await _service.GetPageAsync(query));
        }

        [AllowAnonymous]
        [HttpGet("{id:length(24)}", Name = "GetEquipment")]
        public async Task<ActionResult<EquipmentDto>> Get(string id)
        {
            var item = await _service.GetByIdAsync(id);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<EquipmentDto>> Create(EquipmentDto dto)
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtRoute("GetEquipment", new { id = created.Id }, created);
        }

        [HttpPut("{id:length(24)}")]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Update(string id, EquipmentDto dto)
        {
            var updated = await _service.UpdateAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }

        [HttpDelete("{id:length(24)}")]
        [Authorize(Roles = Roles.Administrateur)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Delete(string id)
        {
            var deleted = await _service.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
