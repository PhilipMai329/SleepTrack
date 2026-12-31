using System.ComponentModel.DataAnnotations;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO de l'administration.</summary>
    public class AdminUserDto
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public string RoleLabel { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public bool IsLocked { get; set; }
        public bool IsCurrentUser { get; set; }
        public int CreditBalance { get; set; }
        public int ReportCount { get; set; }
    }

    public class UpdateLockInputDto
    {
        [Required(ErrorMessage = "Admin_Locked_Required")]
        public bool? Locked { get; set; }
    }

    public class AdminTransactionDto
    {
        public string Id { get; set; } = "";
        public string UserId { get; set; } = "";
        public string UserEmail { get; set; } = "";
        public Sleeptrack.Models.CreditTransactionType Type { get; set; }
        public string TypeLabel { get; set; } = "";
        public int Amount { get; set; }
        public int Balance { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AdminReportDto
    {
        public string Id { get; set; } = "";
        public string UserId { get; set; } = "";
        public string UserEmail { get; set; } = "";
        public DateOnly DateRangeStart { get; set; }
        public DateOnly DateRangeEnd { get; set; }
        public bool HasPdf { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateRoleInputDto
    {
        [Required(ErrorMessage = "Admin_Role_Required")]
        public string? Role { get; set; }
    }
}
