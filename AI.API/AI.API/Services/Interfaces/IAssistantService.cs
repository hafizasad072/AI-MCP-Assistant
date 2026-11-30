using AI.API.Models;

namespace AI.API.Services.Interfaces
{
    public interface IAssistantService
    {
        IAsyncEnumerable<ChatStreamEvent> StreamResponseAsync(string message, CancellationToken cancellationToken = default);
    }
}
