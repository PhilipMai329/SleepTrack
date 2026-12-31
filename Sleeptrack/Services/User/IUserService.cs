using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion des comptes.</summary>
    public interface IUserService
    {
        Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterInputDto input);

        Task<LoginResult> LoginAsync(LoginInputDto input);

        Task<LoginResult> LoginWithGoogleAsync(GoogleLoginInputDto input);

        Task<ServiceResult<UserDto>> CompleteProfileAsync(string userId, CompleteProfileInputDto input);

        Task<UserDto?> GetProfileAsync(string userId);

        Task<string?> GetRoleAsync(string userId, string securityStamp);

        Task<bool> EnsureAdministratorAsync(string email, string password);

        Task<ServiceResult<UserDto>> UpdateProfileAsync(string userId, ProfileInputDto input);

        Task<ServiceResult<AuthResponseDto>> ChangePasswordAsync(string userId, ChangePasswordInputDto input);
    }
}
