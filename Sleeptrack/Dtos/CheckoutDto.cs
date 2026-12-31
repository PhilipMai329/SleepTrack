namespace Sleeptrack.Dtos
{
    public class CreditPackDto
    {
        public int Credits { get; set; }
        public decimal PriceUsd { get; set; }
        public string Name { get; set; } = "";
    }

    /// <summary>DTO de l'achat de crédits.</summary>
    public class CheckoutDto
    {
        public string OrderId { get; set; } = "";
        public string CheckoutUrl { get; set; } = "";
    }
}
