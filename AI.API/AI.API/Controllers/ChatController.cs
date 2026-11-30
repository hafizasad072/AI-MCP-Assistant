using AI.API.Models;
using AI.API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AI.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IOllamaService _ollamaService;
        private readonly IAssistantService _assistantService;
        private readonly ILogger<ChatController> _logger;

        public ChatController(
            IOllamaService ollamaService,
            IAssistantService assistantService,
            ILogger<ChatController> logger)
        {
            _ollamaService = ollamaService;
            _assistantService = assistantService;
            _logger = logger;
        }

        // Regular non-streaming chat endpoint
        [HttpPost]
        public async Task<IActionResult> SendMessage(
            [FromBody] ChatRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var answer = await _ollamaService.GenerateResponseAsync(
                    request.Message,
                    cancellationToken);

                return Ok(new
                {
                    success = true,
                    response = answer
                });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ollama request failed.");

                return StatusCode(502, new
                {
                    success = false,
                    error = "Unable to communicate with Ollama."
                });
            }
        }


        [HttpPost("stream")]
        public async Task StreamMessage(
            [FromBody] ChatRequest request,
            CancellationToken cancellationToken)
        {
            Response.StatusCode = 200;
            Response.ContentType = "text/event-stream";
            Response.Headers.CacheControl = "no-cache";
            Response.Headers.Append("X-Accel-Buffering", "no");

            try
            {
                await foreach (var chatEvent in
                    _assistantService.StreamResponseAsync(
                        request.Message,
                        cancellationToken))
                {
                    var eventJson = JsonSerializer.Serialize(
                        chatEvent,
                        new JsonSerializerOptions(JsonSerializerDefaults.Web)
                    );

                    await Response.WriteAsync(
                        $"data: {eventJson}\n\n",
                        cancellationToken);

                    await Response.Body.FlushAsync(
                        cancellationToken);
                }

                var doneEvent = JsonSerializer.Serialize(
                    new { type = "done" });

                await Response.WriteAsync(
                    $"data: {doneEvent}\n\n",
                    cancellationToken);

                await Response.Body.FlushAsync(
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "Chat streaming request cancelled.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while streaming assistant response.");

                if (Response.HasStarted)
                {
                    var errorEvent = JsonSerializer.Serialize(
                        new
                        {
                            type = "error",
                            content = "An error occurred while generating the response."
                        });

                    await Response.WriteAsync(
                        $"data: {errorEvent}\n\n");

                    await Response.Body.FlushAsync();
                }
                else
                {
                    Response.StatusCode = 500;
                }
            }
        }


    }
}