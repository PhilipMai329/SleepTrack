using Microsoft.AspNetCore.SignalR;
using Sleeptrack.Dtos;
using Sleeptrack.Hubs;

namespace Sleeptrack.Services
{
    /// <summary>Diffusion des messages par SignalR.</summary>
    public class SignalRMessageNotifier : IMessageNotifier
    {
        private readonly IHubContext<ChatHub, IChatHubClient> _hub;
        private readonly ILogger<SignalRMessageNotifier> _logger;

        public SignalRMessageNotifier(IHubContext<ChatHub, IChatHubClient> hub, ILogger<SignalRMessageNotifier> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        public async Task MessageSentAsync(ChatMessageDto message)
        {
            try
            {
                await _hub.Clients.Groups(ChatHub.GroupFor(message.RecipientId), ChatHub.GroupFor(message.SenderId))
                    .MessageReceived(message);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Diffusion du message {MessageId} impossible.", message.Id);
            }
        }
    }
}
