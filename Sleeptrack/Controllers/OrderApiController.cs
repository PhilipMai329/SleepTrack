using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Dtos;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Routes des commandes de crédits.</summary>
    [Route("api/orders")]
    public class OrderApiController : ApiControllerBase
    {
        private readonly IOrderService _service;

        public OrderApiController(IOrderService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(PagedResultDto<OrderDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResultDto<OrderDto>>> GetAll([FromQuery] OrderPageQueryDto query)
        {
            return Ok(await _service.GetPageAsync(CurrentUserId, query));
        }

        [HttpGet("{id:length(24)}")]
        [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderDto>> Get(string id)
        {
            var order = await _service.GetByIdAsync(id, CurrentUserId);
            return order == null ? NotFound() : Ok(order);
        }

        [HttpGet("credit-pack")]
        [ProducesResponseType(typeof(CreditPackDto), StatusCodes.Status200OK)]
        public ActionResult<CreditPackDto> GetCreditPack()
        {
            return Ok(_service.GetCreditPack());
        }

        [HttpPost("checkout")]
        [ProducesResponseType(typeof(CheckoutDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<CheckoutDto>> Checkout()
        {
            try
            {
                var checkout = await _service.StartCreditPurchaseAsync(CurrentUserId);
                return Created($"/api/orders/{checkout.OrderId}", checkout);
            }
            catch (PaymentUnavailableException)
            {
                return TranslatedProblem(StatusCodes.Status503ServiceUnavailable, "Payment_Unavailable");
            }
        }

        [HttpPost("{id:length(24)}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Cancel(string id)
        {
            return await _service.CancelAsync(id, CurrentUserId) ? NoContent() : NotFound();
        }
    }
}
