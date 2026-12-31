using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de la double authentification.</summary>
    public interface ITwoFactorService
    {
        Task<TwoFactorStatusDto?> GetStatusAsync(string userId);

        Task<ServiceResult<TwoFactorSetupDto>> BeginSetupAsync(string userId);

        Task<ServiceResult<RecoveryCodesDto>> EnableAsync(string userId, string code);

        Task<ServiceResult<RecoveryCodesDto>> RegenerateRecoveryCodesAsync(string userId, string password);

        Task<ServiceResult<TwoFactorStatusDto>> DisableAsync(string userId, string password);

        Task<LoginResult> VerifyLoginAsync(TwoFactorLoginInputDto input);
    }
}
