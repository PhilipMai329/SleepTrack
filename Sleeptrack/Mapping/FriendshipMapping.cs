using Sleeptrack.Dtos;
using Sleeptrack.Models;

namespace Sleeptrack.Mapping
{
    /// <summary>Conversions des amitiés.</summary>
    public static class FriendshipMapping
    {
        public static FriendDto ToFriendDto(this Friendship friendship, string userId,
            IReadOnlyDictionary<string, string> emails)
        {
            var otherId = friendship.OtherUserId(userId);
            return new FriendDto
            {
                Id = friendship.Id ?? "",
                UserId = otherId,
                Email = emails.GetValueOrDefault(otherId, ""),
                Since = friendship.AcceptedAt ?? friendship.CreatedAt
            };
        }

        public static FriendRequestDto ToRequestDto(this Friendship friendship, string userId,
            IReadOnlyDictionary<string, string> emails)
        {
            var otherId = friendship.OtherUserId(userId);
            return new FriendRequestDto
            {
                Id = friendship.Id ?? "",
                UserId = otherId,
                Email = emails.GetValueOrDefault(otherId, ""),
                Direction = friendship.RecipientId == userId ? FriendRequestDirection.Received : FriendRequestDirection.Sent,
                CreatedAt = friendship.CreatedAt
            };
        }
    }
}
