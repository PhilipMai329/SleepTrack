using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des scores de sommeil.</summary>
    [Route("api/scores")]
    public class SleepScoreApiController : ApiControllerBase
    {
        private readonly ISleepScoreService _service;

        public SleepScoreApiController(ISleepScoreService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(List<SleepScoreDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<SleepScoreDto>>> GetAll([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            return Ok(await _service.GetByUserAsync(CurrentUserId, from, to));
        }

        [HttpGet("latest")]
        [ProducesResponseType(typeof(LatestScoreDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<LatestScoreDto>> GetLatest()
        {
            return Ok(await _service.GetLatestAsync(CurrentUserId));
        }

        [HttpGet("summary")]
        [ProducesResponseType(typeof(ScoreSummaryDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<ScoreSummaryDto>> GetSummary([FromQuery] int days = 7)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return Ok(await _service.GetSummaryAsync(CurrentUserId, days, today));
        }

        [HttpGet("nights")]
        [ProducesResponseType(typeof(List<NightPointDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<NightPointDto>>> GetNights([FromQuery] int days = 7)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return Ok(await _service.GetNightsAsync(CurrentUserId, days, today));
        }

        [HttpGet("{date}")]
        [ProducesResponseType(typeof(SleepScoreDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SleepScoreDto>> GetByDate(DateOnly date)
        {
            var score = await _service.GetByDateAsync(CurrentUserId, date);
            return score == null ? NotFound() : Ok(score);
        }
    }
}
