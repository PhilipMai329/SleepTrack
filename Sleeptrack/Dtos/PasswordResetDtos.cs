using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO des mots de passe et de la suppression du compte.</summary>
    public class ForgotPasswordInputDto
    {
        [Required(ErrorMessage = "User_Email_Required")]
        [EmailAddress(ErrorMessage = "User_Email_Invalid")]
        public string Email { get; set; } = "";
    }

    public class ResetPasswordInputDto
    {
        [Required(ErrorMessage = "ResetPassword_Error_InvalidLink")]
        public string Token { get; set; } = "";

        [Required(ErrorMessage = "Account_Password_Required")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "User_Password_Length")]
        [PasswordPolicy]
        public string NewPassword { get; set; } = "";
    }

    public class ResetLinkInputDto
    {
        [Required(ErrorMessage = "ResetPassword_Error_InvalidLink")]
        public string Token { get; set; } = "";
    }

    public class ChangePasswordInputDto
    {
        [Required(ErrorMessage = "Account_Password_Required")]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Account_Password_Required")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "User_Password_Length")]
        [PasswordPolicy]
        public string NewPassword { get; set; } = "";
    }

    public class DeleteAccountInputDto
    {
        [Required(ErrorMessage = "Account_Delete_Password_Required")]
        public string Password { get; set; } = "";
    }

    public class MessageDto
    {
        public string Message { get; set; } = "";
    }
}
