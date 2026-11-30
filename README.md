
# Local AI Assistant

A locally hosted AI assistant built with **React, ASP.NET Core, Ollama, and Model Context Protocol (MCP)**.

The application uses Ollama with Llama 3.1 to understand user requests, discover available MCP tools, execute them through a C# MCP client, and stream the final AI response to a modern React chat interface.

## Features

- Modern React chat interface.
- Dark and light themes.
- Local LLM inference using Ollama.
- Llama 3.1 tool calling.
- ASP.NET Core Web API.
- MCP Client and MCP Server integration.
- Dynamic MCP tool discovery.
- Automatic MCP tool execution.
- Streaming AI responses using Server-Sent Events (SSE).
- Visible MCP tool execution activity.
- Display tool arguments and results.
- Location-based date and time retrieval.

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | React |
| Styling | Tailwind CSS |
| Icons | Lucide React |
| Backend | ASP.NET Core Web API |
| Language | C# |
| AI Runtime | Ollama |
| AI Model | Llama 3.1 |
| Tool Integration | Model Context Protocol |
| Streaming | Server-Sent Events |
| MCP Transport | STDIO |


## MCP Client Console

The repository also includes a standalone C# console application demonstrating MCP Client integration.

**[McpClient](https://github.com/hafizasad072/AI-MCP-Assistant/tree/main/McpClient)**

This console application demonstrates how to:

- Connect to an MCP Server.
- Discover available MCP tools.
- Execute MCP tools from a C# application.
- Retrieve and display tool execution results.

It provides a simple starting point for understanding MCP communication independently of the React frontend and ASP.NET Core API.

## Architecture

```text
             React Frontend
                   |
                   |
             HTTP / SSE
                   |
                   v
          ASP.NET Core Web API
                   |
                   v
            AssistantService
                   |
          +--------+--------+
          |                 |
          v                 v
      Ollama API         MCP Client
          |                 |
          v                 v
       Llama 3.1         MCP Server
                            |
                            v
                       C# Tools
```

## How It Works

1. User sends a message through React.
2. React sends the request to the ASP.NET Core API.
3. AssistantService discovers available MCP tools.
4. Available tools are provided to Ollama.
5. Llama 3.1 decides whether a tool is required.
6. MCP Client executes the requested tool.
7. MCP Server returns the tool result.
8. The result is sent back to Ollama.
9. Ollama generates the final response.
10. ASP.NET Core streams the response to React.

## Prerequisites

Install:

- [.NET SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/)
- [Yarn](https://yarnpkg.com/)
- [Ollama](https://ollama.com/)
- Git

## Installation

### 1. Install Ollama Model

Pull Llama 3.1:

```powershell
ollama pull llama3.1
```

Verify installation:

```powershell
ollama list
```

Ollama API:

```text
http://localhost:11434
```

### 2. Configure MCP Server

Build the MCP Server project:

```powershell
dotnet build
```

Ensure the ASP.NET Core API is configured with the correct MCP Server project path.

The MCP Client launches the server using the STDIO transport.

### 3. Configure ASP.NET Core API

Navigate to the API project:

```powershell
cd LocalAI.Api
```

Restore dependencies:

```powershell
dotnet restore
```

Build:

```powershell
dotnet build
```

Run:

```powershell
dotnet run
```

Configure the Ollama URL and model name according to your OllamaOptions configuration:

```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "llama3.1"
  }
}
```

### 4. Run React Frontend

Navigate to the frontend:

```powershell
cd MCP.UI
```

Install dependencies:

```powershell
yarn install
```

Start development server:

```powershell
yarn dev
```

Open:

```text
http://localhost:5173
```

Make sure the API URL in `src/services/chatService.js` matches your ASP.NET Core API URL.

## MCP Tools

The initial example includes:

| Tool | Description |
|---|---|
| get_time_in_location | Retrieves the current date and time for a location |

Example question:

```text
What time is it in Lahore right now?
```

Expected tool execution:

```text
Ollama requested MCP tool:
get_time_in_location

Executing MCP tool:
get_time_in_location

MCP tool completed:
get_time_in_location
```

Example result:

```text
Location: Lahore
Date: Monday, 30 November 2026
Time: 23:52:29
Time Zone: Asia/Karachi
UTC Offset: +05:00
```

## Streaming Events

The backend streams structured events to React.

| Event | Description |
|---|---|
| tool_start | MCP tool execution started |
| tool_complete | MCP tool execution completed |
| content | AI response text chunk |
| done | Response completed |
| error | Error occurred |

Example:

```json
{
  "type": "tool_start",
  "toolName": "get_time_in_location",
  "arguments": "{\"location\":\"Lahore\"}"
}
```

## API Endpoint

### Streaming Chat

```http
POST /api/chat/stream
```

Request:

```json
{
  "message": "What time is it in Lahore right now?"
}
```

Response:

```text
data: {"type":"tool_start",...}

data: {"type":"tool_complete",...}

data: {"type":"content","content":"The current time..."}

data: {"type":"done"}
```

## Project Structure

```text
LocalAI/
│
├── AI.API
│   ├── Configuration/
│   ├── Controllers/
│   │   └── ChatController.cs
│   │
│   ├── Models/
│   │   ├── ChatRequest.cs
│   │   └── ChatStreamEvent.cs
│   │
│   ├── Services/
│   │   ├── Interfaces/
│   │   │   ├── IAssistantService.cs
│   │   │   └── IMcpService.cs
│   │   │
│   │   ├── AssistantService.cs
│   │   └── McpService.cs
│   │
│   └── Program.cs
│
├── McpServer/
│   └── McpServer.csproj
│
└── MCP.UI/
    └── src/
        ├── services/
        │   └── chatService.js
        └── App.jsx
```

## Future Enhancements

- Conversation history and context management.
- Multiple MCP servers.
- Additional MCP tools.
- File upload and document analysis.
- Database integration.
- User authentication.
- Tool execution approval.
- Support for multiple Ollama models.
- Persistent chat sessions.

## Security Considerations

Before exposing the application publicly:

- Implement authentication and authorization.
- Validate MCP tool arguments.
- Restrict access to permitted tools.
- Configure CORS for trusted origins.
- Protect sensitive configuration.
- Apply request limits and execution timeouts.
- Avoid exposing Ollama and MCP servers directly to untrusted networks.

## License

This project is licensed under the MIT License.

See the LICENSE file for details.

Copyright (c) 2026 Asad

## Contributions and suggestions are welcome!
