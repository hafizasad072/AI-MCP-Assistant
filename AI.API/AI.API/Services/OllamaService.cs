using AI.API.Configuration;
using AI.API.Services.Interfaces;
using Microsoft.Extensions.Options;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace AI.API.Services
{
    public class OllamaService : IOllamaService
    {
        private readonly HttpClient _httpClient;
        private readonly OllamaOptions _options;

        public OllamaService(
            HttpClient httpClient,
            IOptions<OllamaOptions> options)
        {
            _httpClient = httpClient;
            _options = options.Value;
        }

        public async Task<string> GenerateResponseAsync(
            string message,
            CancellationToken cancellationToken = default)
        {
            var request = new
            {
                model = _options.Model,
                messages = new[]
                {
                new
                {
                    role = "user",
                    content = message
                }
            },
                stream = false
            };

            using var response = await _httpClient.PostAsJsonAsync(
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

            using var document = JsonDocument.Parse(responseBody);

            if (!document.RootElement.TryGetProperty("message", out var messageElement) ||
                !messageElement.TryGetProperty("content", out var contentElement))
            {
                throw new InvalidOperationException(
                    "Ollama returned an unexpected response.");
            }

            return contentElement.GetString() ?? string.Empty;
        }


        public async IAsyncEnumerable<string> StreamResponseAsync(
            string message,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var request = new
            {
                model = _options.Model,
                messages = new[]
                {
            new
            {
                role = "user",
                content = message
            }
        },
                stream = true
            };

            using var httpRequest = new HttpRequestMessage(
                HttpMethod.Post,
                "/api/chat")
            {
                Content = JsonContent.Create(request)
            };

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(
                    cancellationToken);

                throw new HttpRequestException(
                    $"Ollama returned {(int)response.StatusCode}: {error}");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(
                cancellationToken);

            using var reader = new StreamReader(stream);

            while (true)
            {
                var line = await reader.ReadLineAsync(cancellationToken);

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
                        yield return content;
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
}
