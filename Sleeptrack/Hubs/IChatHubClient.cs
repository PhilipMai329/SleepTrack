using Sleeptrack.Dtos;

namespace Sleeptrack.Hubs
{
    /// <summary>Événements de la messagerie envoyés au navigateur.</summary>
    public interface IChatHubClient
    {
        Task MessageReceived(ChatMessageDto message);
    }
}
