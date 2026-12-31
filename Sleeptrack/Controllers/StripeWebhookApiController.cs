using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack.Services;

namespace Sleeptrack.Controllers
{
    /// <summary>Webhook de Stripe.</summary>
    [Route("api/stripe/webhook")]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class StripeWebhookApiController : ApiControllerBase
    {
        private readonly IOrderService _orders;

        public StripeWebhookApiController(IOrderService orders) => _orders = orders;

        [HttpPost]
        public async Task<IActionResult> Receive()
        {
            string json;
            using (var reader = new StreamReader(Request.Body))
            {
                json = await reader.ReadToEndAsync();
            }

            var valid = await _orders.HandleWebhookAsync(json, Request.Headers["Stripe-Signature"].ToString());

            return valid ? Ok() : BadRequest();
        }
    }
}
