
const API_BASE_URL = "https://localhost:7143";

export async function streamChat(message, onEvent, signal) {
  const response = await fetch(`${API_BASE_URL}/api/chat/stream`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      Accept: "text/event-stream",
    },
    body: JSON.stringify({ message }),
    signal,
  });

  if (!response.ok) {
    const error = await response.text();
    throw new Error(error || `API error: ${response.status}`);
  }

  if (!response.body) {
    throw new Error("Streaming response is not supported.");
  }

  const reader = response.body.getReader();
  const decoder = new TextDecoder();
  let buffer = "";

  try {
    while (true) {
      const { value, done } = await reader.read();

      if (done) break;

      buffer += decoder.decode(value, { stream: true });

      const events = buffer.split(/\r?\n\r?\n/);
      buffer = events.pop() ?? "";

      for (const event of events) {
        const data = event
          .split(/\r?\n/)
          .filter((line) => line.startsWith("data:"))
          .map((line) => line.slice(5).trim())
          .join("");

        if (!data) continue;

        const rawEvent = JSON.parse(data);

        // Support both PascalCase and camelCase.
        const chatEvent = {
          type: rawEvent.type ?? rawEvent.Type,
          content: rawEvent.content ?? rawEvent.Content,
          toolName: rawEvent.toolName ?? rawEvent.ToolName,
          arguments: rawEvent.arguments ?? rawEvent.Arguments,
          result: rawEvent.result ?? rawEvent.Result,
        };

        onEvent(chatEvent);

        if (chatEvent.type === "done") return;

        if (chatEvent.type === "error") {
          throw new Error(chatEvent.content || "AI response failed.");
        }
      }
    }
  } finally {
    reader.releaseLock();
  }
}
