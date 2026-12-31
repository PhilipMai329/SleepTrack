using Sleeptrack.Dtos;

namespace Sleeptrack.Services
{
    /// <summary>Contrat de diffusion des messages.</summary>
    public interface IMessageNotifier
    {
        Task MessageSentAsync(ChatMessageDto message);
    }
}
