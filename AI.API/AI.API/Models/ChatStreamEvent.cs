namespace AI.API.Models
{
    public class ChatStreamEvent
    {
        public string Type { get; set; } = string.Empty;
        public string? Content { get; set; }
        public string? ToolName { get; set; }
        public string? Arguments { get; set; }
        public string? Result { get; set; }
    }
}
