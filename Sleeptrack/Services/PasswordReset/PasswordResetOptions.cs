namespace Sleeptrack.Services
{
    /// <summary>Réglages du mot de passe oublié.</summary>
    public class PasswordResetOptions
    {
        public string ResetUrl { get; set; } = "http://localhost:5173/reinitialiser-mot-de-passe";

        public int TokenLifetimeHours { get; set; } = 2;
    }
}
