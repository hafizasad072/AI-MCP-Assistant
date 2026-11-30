using System.ComponentModel.DataAnnotations;

namespace AI.API.Models
{
    public class ChatRequest
    {
        [Required]
        [StringLength(10000, MinimumLength = 1)]
        public string Message { get; set; } = string.Empty;
    }
}
