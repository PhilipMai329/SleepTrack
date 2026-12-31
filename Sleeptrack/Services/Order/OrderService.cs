using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Achat de crédits.</summary>
    public class OrderService : IOrderService
    {
        public const int CreditPackCredits = 30;
        public const decimal CreditPackPriceUsd = 10m;

        private readonly IOrderRepository _orders;
        private readonly ICreditTransactionService _credits;
        private readonly IPaymentGateway _gateway;
        private readonly StripeOptions _options;
        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly ILogger<OrderService> _logger;

        public OrderService(IOrderRepository orders, ICreditTransactionService credits, IPaymentGateway gateway,
            IOptions<StripeOptions> options, IStringLocalizer<SharedResource> localizer, ILogger<OrderService> logger)
        {
            _orders = orders;
            _credits = credits;
            _gateway = gateway;
            _options = options.Value;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task<PagedResultDto<OrderDto>> GetPageAsync(string userId, OrderPageQueryDto query)
        {
            var page = query.ToPageRequest();
            var orders = await _orders.GetPageByUserAsync(userId, query.Status, page);
            return orders.ToDto(page, order => order.ToDto());
        }

        public async Task<OrderDto?> GetByIdAsync(string id, string userId)
        {
            return (await FindOwnedAsync(id, userId))?.ToDto();
        }

        public CreditPackDto GetCreditPack() => new()
        {
            Credits = CreditPackCredits,
            PriceUsd = CreditPackPriceUsd,
            Name = _localizer["Credits_Pack_Name", CreditPackCredits].Value
        };

        public async Task<CheckoutDto> StartCreditPurchaseAsync(string userId)
        {
            var orderId = _orders.NewId();
            var session = await _gateway.CreateCheckoutSessionAsync(orderId, userId, CreditPackPriceUsd,
                GetCreditPack().Name, _options.SuccessUrl, _options.CancelUrl);

            await _orders.AddAsync(new Order
            {
                Id = orderId,
                UserId = userId,
                StripeSessionId = session.Id,
                AmountUsd = CreditPackPriceUsd,
                CreditsGranted = CreditPackCredits,
                Status = OrderStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });

            return new CheckoutDto { OrderId = orderId, CheckoutUrl = session.Url };
        }

        public async Task<bool> HandleWebhookAsync(string json, string signatureHeader)
        {
            if (!_gateway.TryParseWebhookEvent(json, signatureHeader, out var paymentEvent))
            {
                return false;
            }

            if (paymentEvent == null)
            {
                return true;
            }

            if (paymentEvent.Outcome == PaymentOutcome.Paid)
            {
                await ConfirmPaymentAsync(paymentEvent.SessionId);
            }
            else
            {
                var order = await _orders.GetByStripeSessionIdAsync(paymentEvent.SessionId);
                if (order?.Id != null)
                {
                    await _orders.TryMarkFailedAsync(order.Id);
                }
            }

            return true;
        }

        public async Task<PaymentConfirmationResult> ConfirmPaymentAsync(string stripeSessionId)
        {
            var order = await _orders.GetByStripeSessionIdAsync(stripeSessionId);
            if (order?.Id == null || order.UserId == null)
            {
                _logger.LogWarning("Paiement Stripe reçu pour une session inconnue : {SessionId}.", stripeSessionId);
                return PaymentConfirmationResult.UnknownOrder;
            }

            var purchase = await _credits.AddPurchaseAsync(order.UserId, order.CreditsGranted, order.Id);

            await _orders.TryMarkPaidAsync(order.Id);

            return purchase != null ? PaymentConfirmationResult.Credited : PaymentConfirmationResult.AlreadyProcessed;
        }

        public async Task<bool> CancelAsync(string orderId, string userId)
        {
            var order = await FindOwnedAsync(orderId, userId);
            return order?.Id != null && await _orders.TryMarkFailedAsync(order.Id);
        }

        private async Task<Order?> FindOwnedAsync(string id, string userId)
        {
            var order = await _orders.GetByIdAsync(id);
            return order != null && order.UserId == userId ? order : null;
        }
    }
}
