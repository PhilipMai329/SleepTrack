using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des crédits.</summary>
    [Route("api/credits")]
    public class CreditTransactionApiController : ApiControllerBase
    {
        private readonly ICreditTransactionService _service;

        public CreditTransactionApiController(ICreditTransactionService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(CreditSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<CreditSummaryDto>> Get([FromQuery] CreditPageQueryDto query)
        {
            return Ok(await _service.GetSummaryAsync(CurrentUserId, query));
        }
    }
}
