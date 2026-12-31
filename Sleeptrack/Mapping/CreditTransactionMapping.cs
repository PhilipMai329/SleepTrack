using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des transactions de crédits.</summary>
    public static class CreditTransactionMapping
    {
        public static CreditTransactionDto ToDto(this CreditTransaction transaction, string typeLabel) => new()
        {
            Id = transaction.Id ?? "",
            Type = transaction.Type,
            TypeLabel = typeLabel,
            Amount = transaction.Amount,
            Balance = transaction.Balance,
            CreatedAt = transaction.CreatedAt,
            ReferenceId = transaction.ReferenceId
        };
    }
}
