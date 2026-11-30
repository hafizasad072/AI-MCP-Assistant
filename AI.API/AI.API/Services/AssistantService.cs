using AI.API.Configuration;
using AI.API.Models;
using AI.API.Services.Interfaces;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AI.API.Services;

public class AssistantService : IAssistantService
{
    private readonly IMcpService _mcpService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly OllamaOptions _options;
    private readonly ILogger<AssistantService> _logger;

    private const int MaxToolRounds = 5;

    public AssistantService(
        IMcpService mcpService,
        IHttpClientFactory httpClientFactory,
        IOptions<OllamaOptions> options,
        ILogger<AssistantService> logger)
    {
        _mcpService = mcpService;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async IAsyncEnumerable<ChatStreamEvent> StreamResponseAsync(
        string message,
        [EnumeratorCancellation]
        CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient("Ollama");

        // 1. Discover MCP tools.
        var mcpTools = await _mcpService.GetToolsAsync(
            cancellationToken);

        // 2. Convert MCP tools to Ollama function definitions.
        var ollamaTools = mcpTools.Select(tool => new
        {
            type = "function",
            function = new
            {
                name = tool.Name,
                description = tool.Description,
                parameters = JsonNode.Parse(
                    tool.JsonSchema.GetRawText())
            }
        }).ToArray();

        // 3. Initialize conversation.
        var messages = new JsonArray
        {
            new JsonObject
            {
                ["role"] = "system",
                ["content"] =
                    "You are a helpful local AI assistant. " +
                    "Use available tools whenever necessary. " +
                    "For current date and time questions, always " +
                    "use the appropriate date/time tool. " +
                    "Never guess current date or time. " +
                    "After receiving tool results, explain them clearly."
            },
            new JsonObject
            {
                ["role"] = "user",
                ["content"] = message
            }
        };

        // 4. Tool-calling loop.
        for (var round = 0; round < MaxToolRounds; round++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var request = new
            {
                model = _options.Model,
                messages,
                tools = ollamaTools,
                stream = false
            };

            using var response = await client.PostAsJsonAsync(
                "/api/chat",
                request,
                cancellationToken);

            var responseBody = await response.Content.ReadAsStringAsync(
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Ollama returned {(int)response.StatusCode}: {responseBody}");
            }

            var responseJson =
                JsonNode.Parse(responseBody) as JsonObject;

            if (responseJson?["message"] is not JsonObject assistantMessage)
            {
                throw new InvalidOperationException(
                    "Invalid Ollama response.");
            }

            var toolCalls =
                assistantMessage["tool_calls"] as JsonArray;

            // No more tools required.
            if (toolCalls == null || toolCalls.Count == 0)
            {
                break;
            }

            messages.Add(
                (JsonObject)assistantMessage.DeepClone());

            // 5. Execute MCP tools.
            foreach (var toolCall in toolCalls)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var function = toolCall?["function"];

                var toolName =
                    function?["name"]?.GetValue<string>();

                if (string.IsNullOrWhiteSpace(toolName))
                {
                    throw new InvalidOperationException(
                        "Ollama requested a tool without a name.");
                }

                var arguments =
                    function?["arguments"] as JsonObject
                    ?? new JsonObject();

                var argumentsJson = arguments.ToJsonString();

                _logger.LogInformation(
                    "Ollama requested MCP tool: {ToolName}",
                    toolName);

                // Notify frontend: tool started.
                yield return new ChatStreamEvent
                {
                    Type = "tool_start",
                    ToolName = toolName,
                    Arguments = argumentsJson
                };

                var toolResult = await _mcpService.CallToolAsync(
                    toolName,
                    arguments,
                    cancellationToken);

                if (toolResult.IsError ?? false)
                {
                    throw new InvalidOperationException(
                        $"MCP tool '{toolName}' returned an error.");
                }

                var toolOutput = string.Join(
                    Environment.NewLine,
                    toolResult.Content
                        .OfType<ModelContextProtocol.Protocol.TextContentBlock>()
                        .Select(x => x.Text));

                _logger.LogInformation(
                    "MCP tool completed: {ToolName}",
                    toolName);

                // Notify frontend: tool completed.
                yield return new ChatStreamEvent
                {
                    Type = "tool_complete",
                    ToolName = toolName,
                    Arguments = argumentsJson,
                    Result = toolOutput
                };

                // 6. Send result back to Ollama.
                messages.Add(new JsonObject
                {
                    ["role"] = "tool",
                    ["tool_name"] = toolName,
                    ["content"] = toolOutput
                });
            }
        }

        // 7. Stream final AI response.
        var finalRequest = new
        {
            model = _options.Model,
            messages,
            stream = true
        };

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/chat")
        {
            Content = JsonContent.Create(finalRequest)
        };

        using var finalResponse = await client.SendAsync(
            httpRequest,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (!finalResponse.IsSuccessStatusCode)
        {
            var error = await finalResponse.Content.ReadAsStringAsync(
                cancellationToken);

            throw new HttpRequestException(
                $"Ollama returned {(int)finalResponse.StatusCode}: {error}");
        }

        await using var stream =
            await finalResponse.Content.ReadAsStreamAsync(
                cancellationToken);

        using var reader = new StreamReader(stream);

        while (true)
        {
            var line = await reader.ReadLineAsync(
                cancellationToken);

            if (line == null)
                break;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            using var document = JsonDocument.Parse(line);

            var root = document.RootElement;

            if (root.TryGetProperty("error", out var errorElement))
            {
                throw new InvalidOperationException(
                    $"Ollama error: {errorElement.GetString()}");
            }

            if (root.TryGetProperty("message", out var messageElement) &&
                messageElement.TryGetProperty("content", out var contentElement))
            {
                var content = contentElement.GetString();

                if (!string.IsNullOrEmpty(content))
                {
                    yield return new ChatStreamEvent
                    {
                        Type = "content",
                        Content = content
                    };
                }
            }

            if (root.TryGetProperty("done", out var doneElement) &&
                doneElement.GetBoolean())
            {
                break;
            }
        }
    }
}
