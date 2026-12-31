using System.ComponentModel.DataAnnotations;
using Sleeptrack.Models;

namespace Sleeptrack.Dtos
{
    /// <summary>DTO des amis.</summary>
    public class FriendRequestInputDto
    {
        [Required(ErrorMessage = "User_Email_Required")]
        [EmailAddress(ErrorMessage = "User_Email_Invalid")]
        public string Email { get; set; } = "";
    }

    public class FriendDto
    {
        public string Id { get; set; } = "";

        public string UserId { get; set; } = "";

        public string Email { get; set; } = "";

        public DateTime Since { get; set; }
    }

    public class FriendRequestDto
    {
        public string Id { get; set; } = "";

        public string UserId { get; set; } = "";

        public string Email { get; set; } = "";

        public FriendRequestDirection Direction { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class FriendRequestPageQueryDto : PageQueryDto
    {
        public FriendRequestDirection Direction { get; set; } = FriendRequestDirection.Received;
    }
}
