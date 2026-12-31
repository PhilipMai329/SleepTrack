using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO de la connexion avec Google.</summary>
    public class GoogleLoginInputDto
    {
        [Required(ErrorMessage = "Login_Google_Error")]
        [StringLength(4096, ErrorMessage = "Login_Google_Error")]
        public string Credential { get; set; } = "";

        public string? DeviceToken { get; set; }
    }

    public class GoogleConfigDto
    {
        public bool Enabled { get; set; }
        public string? ClientId { get; set; }
    }

    public class CompleteProfileInputDto : ProfileInputDto
    {
        [Range(typeof(bool), "true", "true", ErrorMessage = "Register_Consent_Required")]
        public bool Consent { get; set; }
    }
}
