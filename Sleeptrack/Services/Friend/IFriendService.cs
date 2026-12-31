using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de gestion des amis.</summary>
    public interface IFriendService
    {
        Task<PagedResultDto<FriendDto>> GetFriendsPageAsync(string userId, PageQueryDto query);

        Task<PagedResultDto<FriendRequestDto>> GetRequestsPageAsync(string userId, FriendRequestPageQueryDto query);

        Task<ServiceResult<bool>> SendRequestAsync(string userId, string email);

        Task<ServiceResult<FriendDto>> AcceptAsync(string id, string userId);

        Task<bool> DeclineAsync(string id, string userId);

        Task<bool> RemoveAsync(string id, string userId);
    }
}
