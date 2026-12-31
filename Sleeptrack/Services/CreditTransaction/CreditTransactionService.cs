using Microsoft.Extensions.Localization;
using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Gestion des crédits.</summary>
    public class CreditTransactionService : ICreditTransactionService
    {
        public const int WelcomeCredits = 10;

        private readonly ICreditTransactionRepository _repository;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public CreditTransactionService(ICreditTransactionRepository repository, IStringLocalizer<SharedResource> localizer)
        {
            _repository = repository;
            _localizer = localizer;
        }

        public Task<int> GetBalanceAsync(string userId) => _repository.GetBalanceAsync(userId);

        public async Task<CreditSummaryDto> GetSummaryAsync(string userId, CreditPageQueryDto query)
        {
            var page = query.ToPageRequest();
            var transactions = await _repository.GetPageByUserAsync(userId, query.Type, page);
            return new CreditSummaryDto
            {
                Balance = await _repository.GetBalanceAsync(userId),
                Transactions = transactions.ToDto(page, transaction => transaction.ToDto(TypeLabel(transaction.Type)))
            };
        }

        public Task<CreditTransaction?> GrantWelcomeCreditsAsync(string userId) =>
            _repository.AddAsync(userId, CreditTransactionType.FreeGrant, WelcomeCredits);

        public Task<CreditTransaction?> AddPurchaseAsync(string userId, int credits, string orderId)
        {
            if (credits <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(credits), "Le nombre de crédits doit être positif.");
            }

            return _repository.AddAsync(userId, CreditTransactionType.Purchase, credits, orderId);
        }

        public Task<CreditTransaction?> SpendAsync(string userId, int credits, string? referenceId = null)
        {
            if (credits <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(credits), "Le nombre de crédits doit être positif.");
            }

            return _repository.AddAsync(userId, CreditTransactionType.Spend, -credits, referenceId);
        }

        private string TypeLabel(CreditTransactionType type)
        {
            var key = type switch
            {
                CreditTransactionType.FreeGrant => "Credits_Type_FreeGrant",
                CreditTransactionType.Purchase => "Credits_Type_Purchase",
                CreditTransactionType.Spend => "Credits_Type_Spend",
                _ => "Credits_Type_Other"
            };
            return _localizer[key].Value;
        }
    }
}
