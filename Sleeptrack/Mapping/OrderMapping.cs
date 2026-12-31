using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des commandes.</summary>
    public static class OrderMapping
    {
        public static OrderDto ToDto(this Order order) => new()
        {
            Id = order.Id ?? "",
            AmountUsd = order.AmountUsd,
            Status = order.Status,
            CreditsGranted = order.CreditsGranted,
            CreatedAt = order.CreatedAt
        };
    }
}
