namespace Sleeptrack.Services
{
    /// <summary>Contrat du mot de passe oublié.</summary>
    public interface IPasswordResetService
    {
        Task RequestResetAsync(string email, CancellationToken cancellationToken = default);

        Task<bool> ResetPasswordAsync(string token, string newPassword);

        Task<string?> GetEmailForTokenAsync(string token);
    }
}
