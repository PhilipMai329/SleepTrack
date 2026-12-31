using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Gestion des amis.</summary>
    public class FriendService : IFriendService
    {
        private readonly IFriendshipRepository _friendships;
        private readonly IUserRepository _users;

        public FriendService(IFriendshipRepository friendships, IUserRepository users)
        {
            _friendships = friendships;
            _users = users;
        }

        public async Task<PagedResultDto<FriendDto>> GetFriendsPageAsync(string userId, PageQueryDto query)
        {
            var page = query.ToPageRequest();
            var friendships = await _friendships.GetFriendsPageAsync(userId, page);
            var emails = await EmailsOfOthersAsync(friendships.Items, userId);
            return friendships.ToDto(page, friendship => friendship.ToFriendDto(userId, emails));
        }

        public async Task<PagedResultDto<FriendRequestDto>> GetRequestsPageAsync(string userId, FriendRequestPageQueryDto query)
        {
            var page = query.ToPageRequest();
            var requests = await _friendships.GetRequestsPageAsync(userId, query.Direction, page);
            var emails = await EmailsOfOthersAsync(requests.Items, userId);
            return requests.ToDto(page, friendship => friendship.ToRequestDto(userId, emails));
        }

        public async Task<ServiceResult<bool>> SendRequestAsync(string userId, string email)
        {
            var me = await _users.GetByIdAsync(userId);
            if (me == null)
            {
                return ServiceResult<bool>.NotFound();
            }

            var normalized = email.Trim().ToLowerInvariant();
            if (normalized == me.Email)
            {
                return ServiceResult<bool>.Invalid(nameof(FriendRequestInputDto.Email), "Friends_Error_Self");
            }

            var friend = await _users.FindByEmailAsync(normalized);
            if (friend?.Id == null)
            {
                return ServiceResult<bool>.Ok(true);
            }

            try
            {
                await _friendships.AddAsync(new Friendship
                {
                    RequesterId = userId,
                    RecipientId = friend.Id,
                    PairKey = Friendship.PairKeyFor(userId, friend.Id),
                    Status = FriendshipStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                });
            }
            catch (DuplicateKeyException)
            {
            }

            return ServiceResult<bool>.Ok(true);
        }

        public async Task<ServiceResult<FriendDto>> AcceptAsync(string id, string userId)
        {
            if (!await _friendships.TryAcceptAsync(id, userId, DateTime.UtcNow))
            {
                return ServiceResult<FriendDto>.NotFound();
            }

            var friendship = await _friendships.GetByIdAsync(id);
            if (friendship == null)
            {
                return ServiceResult<FriendDto>.NotFound();
            }

            var emails = await EmailsOfOthersAsync([friendship], userId);
            return ServiceResult<FriendDto>.Ok(friendship.ToFriendDto(userId, emails));
        }

        public Task<bool> DeclineAsync(string id, string userId) => _friendships.DeleteReceivedRequestAsync(id, userId);

        public Task<bool> RemoveAsync(string id, string userId) => _friendships.DeleteForParticipantAsync(id, userId);

        private Task<Dictionary<string, string>> EmailsOfOthersAsync(IEnumerable<Friendship> friendships, string userId)
        {
            var ids = friendships.Select(friendship => friendship.OtherUserId(userId)).Distinct().ToList();
            return _users.GetEmailsByIdsAsync(ids);
        }
    }
}
