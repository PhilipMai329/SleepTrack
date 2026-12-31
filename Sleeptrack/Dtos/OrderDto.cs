using Sleeptrack.Models;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO d'une commande.</summary>
    public class OrderDto
    {
        public string Id { get; set; } = "";
        public decimal AmountUsd { get; set; }
        public OrderStatus Status { get; set; }
        public int CreditsGranted { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
