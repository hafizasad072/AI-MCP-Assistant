namespace AI.API.Services.Interfaces
{
    public interface IOllamaService
    {
        Task<string> GenerateResponseAsync(
            string message,
            CancellationToken cancellationToken = default);
        IAsyncEnumerable<string> StreamResponseAsync(
        string message,
        CancellationToken cancellationToken = default);
    }
}
