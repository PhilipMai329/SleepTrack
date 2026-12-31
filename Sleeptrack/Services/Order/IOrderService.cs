using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    public enum PaymentConfirmationResult
    {
        Credited,
        AlreadyProcessed,
        UnknownOrder
    }

    /// <summary>Contrat de l'achat de crédits.</summary>
    public interface IOrderService
    {
        Task<PagedResultDto<OrderDto>> GetPageAsync(string userId, OrderPageQueryDto query);

        Task<OrderDto?> GetByIdAsync(string id, string userId);

        CreditPackDto GetCreditPack();

        Task<CheckoutDto> StartCreditPurchaseAsync(string userId);

        Task<bool> HandleWebhookAsync(string json, string signatureHeader);

        Task<PaymentConfirmationResult> ConfirmPaymentAsync(string stripeSessionId);

        Task<bool> CancelAsync(string orderId, string userId);
    }
}
