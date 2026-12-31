using Sleeptrack.Models;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO des crédits.</summary>
    public class CreditTransactionDto
    {
        public string Id { get; set; } = "";
        public CreditTransactionType Type { get; set; }
        public string TypeLabel { get; set; } = "";
        public int Amount { get; set; }
        public int Balance { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ReferenceId { get; set; }
    }

    public class CreditSummaryDto
    {
        public int Balance { get; set; }
        public PagedResultDto<CreditTransactionDto> Transactions { get; set; } = new();
    }
}
