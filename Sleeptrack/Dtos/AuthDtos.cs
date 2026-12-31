using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO du profil, de l'inscription et de la connexion.</summary>
    public class ProfileInputDto
    {
        [Required(ErrorMessage = "Account_DateOfBirth_Required")]
        public DateOnly? DateOfBirth { get; set; }

        [Required(ErrorMessage = "User_TimeZone_Required")]
        [StringLength(64, ErrorMessage = "User_TimeZone_Required")]
        public string TimeZone { get; set; } = "America/Toronto";

        [Required(ErrorMessage = "Account_TargetSleepHours_Required")]
        [Range(3.0, 14.0, ErrorMessage = "User_TargetSleepHours_Range")]
        public decimal? TargetSleepHours { get; set; }

        [StringLength(500, ErrorMessage = "User_Goal_MaxLength")]
        public string? Goal { get; set; }
    }

    public class RegisterInputDto : ProfileInputDto
    {
        [Required(ErrorMessage = "User_Email_Required")]
        [EmailAddress(ErrorMessage = "User_Email_Invalid")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Account_Password_Required")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "User_Password_Length")]
        [PasswordPolicy]
        public string Password { get; set; } = "";

        [Range(typeof(bool), "true", "true", ErrorMessage = "Register_Consent_Required")]
        public bool Consent { get; set; }
    }

    public class LoginInputDto
    {
        [Required(ErrorMessage = "User_Email_Required")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Account_Password_Required")]
        public string Password { get; set; } = "";

        public string? DeviceToken { get; set; }
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } = "";
        public DateTime ExpiresAt { get; set; }
        public UserDto User { get; set; } = new();

        public bool TwoFactorRequired { get; set; }
        public string? TwoFactorToken { get; set; }

        public string? DeviceToken { get; set; }
    }
}
