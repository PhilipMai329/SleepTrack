using Sleeptrack.Dtos;
using Sleeptrack.Mapping;
using Sleeptrack.Models;
using Sleeptrack.Repositories;

namespace Sleeptrack.Services
{
    /// <summary>Messagerie entre amis.</summary>
    public class MessageService : IMessageService
    {
        private readonly IMessageRepository _messages;
        private readonly IFriendshipRepository _friendships;
        private readonly IMessageNotifier _notifier;

        public MessageService(IMessageRepository messages, IFriendshipRepository friendships, IMessageNotifier notifier)
        {
            _messages = messages;
            _friendships = friendships;
            _notifier = notifier;
        }

        public async Task<PagedResultDto<ChatMessageDto>> GetConversationPageAsync(string userId, string friendId, PageQueryDto query)
        {
            var page = query.ToPageRequest();
            var messages = await _messages.GetConversationPageAsync(Message.ConversationKeyFor(userId, friendId), page);
            return messages.ToDto(page, message => message.ToDto());
        }

        public async Task<ChatMessageDto?> SendAsync(string userId, string friendId, string text)
        {
            if (!await _friendships.AreFriendsAsync(userId, friendId))
            {
                return null;
            }

            var message = new Message
            {
                SenderId = userId,
                RecipientId = friendId,
                ConversationKey = Message.ConversationKeyFor(userId, friendId),
                Text = text.Trim(),
                SentAt = DateTime.UtcNow
            };
            await _messages.AddAsync(message);

            var dto = message.ToDto();
            await _notifier.MessageSentAsync(dto);
            return dto;
        }

        public Task<long> MarkReadAsync(string userId, string friendId) =>
            _messages.MarkConversationReadAsync(userId, Message.ConversationKeyFor(userId, friendId), DateTime.UtcNow);

        public async Task<UnreadCountDto> GetUnreadCountAsync(string userId) =>
            new() { Count = await _messages.CountUnreadAsync(userId) };
    }
}
