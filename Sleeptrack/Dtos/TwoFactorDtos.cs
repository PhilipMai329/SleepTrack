using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO de la double authentification.</summary>
    public class TwoFactorStatusDto
    {
        public bool Enabled { get; set; }
        public DateTime? EnabledAt { get; set; }
        public int RecoveryCodesLeft { get; set; }
        public int RecoveryCodesTotal { get; set; }
    }

    public class TwoFactorSetupDto
    {
        public string SharedKey { get; set; } = "";
        public string AuthenticatorUri { get; set; } = "";
    }

    public class TwoFactorCodeInputDto
    {
        [Required(ErrorMessage = "TwoFactor_Code_Required")]
        public string Code { get; set; } = "";
    }

    public class TwoFactorPasswordInputDto
    {
        [Required(ErrorMessage = "Account_Password_Required")]
        public string Password { get; set; } = "";
    }

    public class RecoveryCodesDto
    {
        public List<string> RecoveryCodes { get; set; } = [];
    }

    public class TwoFactorLoginInputDto
    {
        [Required(ErrorMessage = "User_Email_Required")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "TwoFactor_Error_Expired")]
        public string TwoFactorToken { get; set; } = "";

        public string? Code { get; set; }

        public string? RecoveryCode { get; set; }

        public bool RememberDevice { get; set; }
    }
}
