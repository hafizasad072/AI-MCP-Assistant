using AI.API.Services.Interfaces;
using AI.API.Configuration;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json.Nodes;

namespace AI.API.Services
{
    public class McpService : IMcpService, IAsyncDisposable
    {
        private readonly McpOptions _options;
        private readonly ILogger<McpService> _logger;

        private McpClient? _client;
        private readonly SemaphoreSlim _initializationLock = new(1, 1);

        public McpService(
            IOptions<McpOptions> options,
            ILogger<McpService> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task InitializeAsync(
            CancellationToken cancellationToken = default)
        {
            if (_client != null)
                return;

            await _initializationLock.WaitAsync(cancellationToken);

            try
            {
                if (_client != null)
                    return;

                var serverProjectPath = Path.GetFullPath(
                    _options.ServerProjectPath,
                    AppContext.BaseDirectory
                );

                if (!File.Exists(serverProjectPath))
                {
                    throw new FileNotFoundException(
                        "MCP server project was not found.",
                        serverProjectPath
                    );
                }

                _logger.LogInformation(
                    "Starting MCP server: {Path}",
                    serverProjectPath
                );

                var transport = new StdioClientTransport(
                    new StdioClientTransportOptions
                    {
                        Name = "Local MCP Server",
                        Command = "dotnet",
                        Arguments =
                        [
                            "run",
                        "--project",
                        serverProjectPath,
                        "--no-build"
                        ],
                        WorkingDirectory =
                            Path.GetDirectoryName(serverProjectPath)!
                    }
                );

                _client = await McpClient.CreateAsync(
                    transport,
                    cancellationToken: cancellationToken
                );

                _logger.LogInformation(
                    "MCP server connected successfully."
                );
            }
            finally
            {
                _initializationLock.Release();
            }
        }

        public async Task<IList<McpClientTool>> GetToolsAsync(
            CancellationToken cancellationToken = default)
        {
            await InitializeAsync(cancellationToken);

            return await _client!.ListToolsAsync(
                cancellationToken: cancellationToken
            );
        }

        public async Task<CallToolResult> CallToolAsync(
            string toolName,
            JsonObject arguments,
            CancellationToken cancellationToken = default)
        {
            await InitializeAsync(cancellationToken);

            var argumentsDictionary =
                System.Text.Json.JsonSerializer.Deserialize<
                    Dictionary<string, object?>>(
                        arguments.ToJsonString()
                    ) ?? new Dictionary<string, object?>();

            _logger.LogInformation(
                "Executing MCP tool: {ToolName}",
                toolName
            );

            return await _client!.CallToolAsync(
                toolName,
                argumentsDictionary,
                cancellationToken: cancellationToken
            );
        }

        public async ValueTask DisposeAsync()
        {
            if (_client is IAsyncDisposable disposable)
            {
                await disposable.DisposeAsync();
            }

            _initializationLock.Dispose();
        }
    }
}
