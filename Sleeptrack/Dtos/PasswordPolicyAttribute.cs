using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>Règles de complexité des mots de passe.</summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class PasswordPolicyAttribute : ValidationAttribute
    {
        public PasswordPolicyAttribute() : base("User_Password_Complexity")
        {
        }

        public override bool IsValid(object? value) =>
            value is not string password || password.Length == 0 || IsStrong(password);

        public static bool IsStrong(string password) =>
            password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit)
            && password.Any(c => !char.IsLetterOrDigit(c));
    }
}
