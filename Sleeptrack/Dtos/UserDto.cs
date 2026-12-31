namespace Sleeptrack.Dtos
{
    /// <summary>Profil de l'utilisateur connecté.</summary>
    public class UserDto
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public DateOnly DateOfBirth { get; set; }
        public string TimeZone { get; set; } = "";
        public decimal TargetSleepHours { get; set; }
        public string? Goal { get; set; }
        public DateTime CreatedAt { get; set; }

        public bool ProfileIncomplete { get; set; }

        public bool HasPassword { get; set; }

        public bool GoogleLinked { get; set; }
    }
}
