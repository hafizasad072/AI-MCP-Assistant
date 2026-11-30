using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json.Nodes;

namespace AI.API.Services.Interfaces
{
    public interface IMcpService
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);

        Task<IList<McpClientTool>> GetToolsAsync(
            CancellationToken cancellationToken = default);

        Task<CallToolResult> CallToolAsync(
            string toolName,
            JsonObject arguments,
            CancellationToken cancellationToken = default);
    }
}
