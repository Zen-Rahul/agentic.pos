# Agentic.POS.API

ASP.NET Core API that provides a chat endpoint for the POS assistant. It forwards user messages to an OpenCode server session and returns the assistant reply. OpenCode (configured in this project) can use the POS MCP server to answer data questions.

## Endpoints

- `POST /api/agent/chat` — JSON request/response
  - body: `{ "message": "..." , "sessionId": "optional" }`
  - response: `{ "sessionId": "...", "reply": "..." }`
- `POST /api/agent/chat/stream` — SSE (`text/event-stream`)
  - emits events: `status`, `message` (AgentResponse JSON), `done` (or `error`)

Swagger UI: `/swagger` (when running).

## Configuration

`appsettings.json`:

```json
{
  "OpenCode": {
    "BaseUrl": "http://127.0.0.1:4096",
    "Agent": "pos-assistant",
    "Model": "opencode/iceman-free",
    "Directory": "D:\\Source\\Agentic.POS\\Agentic.POS\\Agentic.POS.API"
  }
}
```

Also required (user-secrets/env as appropriate):
- `OpenCode:Username` (default `opencode`)
- `OpenCode:Password`
- API key for this API: `AgenticApi:ApiKey` (header `X-API-Key`, see `Middleware/ApiKeyMiddleware.cs`)

## OpenCode / MCP

OpenCode project config: `.opencode/opencode.json` (MCP server + default agent).
Agent prompt: `.opencode/agents/pos-assistant.md`.

The configured MCP server (`pos`) points to the POS MCP endpoint and expects `POS_MCP_API_KEY` in the OpenCode environment.

## Run locally

```powershell
dotnet run --project Agentic.POS.API/Agentic.POS.API.csproj
```

Ensure the OpenCode server and POS MCP server are running.

## Build

```powershell
dotnet build Agentic.POS.API/Agentic.POS.API.csproj
```
