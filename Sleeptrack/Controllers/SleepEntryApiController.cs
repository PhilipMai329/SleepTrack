using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des nuits de sommeil.</summary>
    [Route("api/sleep-entries")]
    public class SleepEntryApiController : ApiControllerBase
    {
        private readonly ISleepEntryService _service;

        public SleepEntryApiController(ISleepEntryService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<SleepEntryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<SleepEntryDto>>> GetAll([FromQuery] DateRangePageQueryDto query)
        {
            return Ok(await _service.GetPageAsync(CurrentUserId, query));
        }

        [HttpGet("{id:length(24)}", Name = "GetSleepEntry")]
        [ProducesResponseType(typeof(SleepEntryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SleepEntryDto>> Get(string id)
        {
            var entry = await _service.GetByIdAsync(id, CurrentUserId);
            return entry == null ? NotFound() : Ok(entry);
        }

        [HttpPost]
        [ProducesResponseType(typeof(SleepEntryDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<SleepEntryDto>> Create(SleepEntryInputDto input)
        {
            var result = await _service.CreateAsync(CurrentUserId, input);
            if (result.Status != ServiceStatus.Ok)
            {
                return ValidationFailure(result.Errors);
            }

            return CreatedAtRoute("GetSleepEntry", new { id = result.Value!.Id }, result.Value);
        }

        [HttpPut("{id:length(24)}")]
        [ProducesResponseType(typeof(SleepEntryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SleepEntryDto>> Update(string id, SleepEntryInputDto input)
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
