using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des habitudes.</summary>
    [Route("api/habit-entries")]
    public class HabitEntryApiController : ApiControllerBase
    {
        private readonly IHabitEntryService _service;

        public HabitEntryApiController(IHabitEntryService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<HabitEntryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<HabitEntryDto>>> GetAll([FromQuery] DateRangePageQueryDto query)
        {
            return Ok(await _service.GetPageAsync(CurrentUserId, query));
        }

        [HttpGet("{id:length(24)}", Name = "GetHabitEntry")]
        [ProducesResponseType(typeof(HabitEntryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<HabitEntryDto>> Get(string id)
        {
            var entry = await _service.GetByIdAsync(id, CurrentUserId);
            return entry == null ? NotFound() : Ok(entry);
        }

        [HttpPost]
        [ProducesResponseType(typeof(HabitEntryDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<HabitEntryDto>> Create(HabitEntryInputDto input)
        {
            var result = await _service.CreateAsync(CurrentUserId, input);
            if (result.Status != ServiceStatus.Ok)
            {
                return ValidationFailure(result.Errors);
            }

            return CreatedAtRoute("GetHabitEntry", new { id = result.Value!.Id }, result.Value);
        }

        [HttpPut("{id:length(24)}")]
        [ProducesResponseType(typeof(HabitEntryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<HabitEntryDto>> Update(string id, HabitEntryInputDto input)
        {
            return FromResult(await _service.UpdateAsync(id, CurrentUserId, input));
        }

        [HttpDelete("{id:length(24)}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(string id)
        {
            return await _service.DeleteAsync(id, CurrentUserId) ? NoContent() : NotFound();
        }
    }
}
