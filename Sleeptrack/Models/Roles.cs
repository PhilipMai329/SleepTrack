namespace Sleeptrack.Models
{
    /// <summary>Rôles de l'application.</summary>
    public static class Roles
    {
        public const string Utilisateur = "Utilisateur";
        public const string Administrateur = "Administrateur";

        public static readonly IReadOnlyList<string> All = [Utilisateur, Administrateur];

        public static bool IsValid(string? role) => role != null && All.Contains(role);
    }
}
