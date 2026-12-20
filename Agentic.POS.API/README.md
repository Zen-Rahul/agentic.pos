# Agentic.POS.API

<p>
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img alt="C#" src="https://img.shields.io/badge/C%23-ASP.NET_Core-239120?style=for-the-badge&logo=csharp&logoColor=white" />
  <img alt="OpenCode" src="https://img.shields.io/badge/OpenCode-Agent_Runtime-111827?style=for-the-badge&logo=github&logoColor=white" />
  <img alt="MCP" src="https://img.shields.io/badge/MCP-Client_Config-0F766E?style=for-the-badge&logo=protocolsdotio&logoColor=white" />
  <img alt="Swagger" src="https://img.shields.io/badge/Swagger-OpenAPI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black" />
  <img alt="SSE" src="https://img.shields.io/badge/SSE-Streaming-2563EB?style=for-the-badge&logo=icloud&logoColor=white" />
  <img alt="Bootstrap" src="https://img.shields.io/badge/Bootstrap-UI-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white" />
  <img alt="API Key" src="https://img.shields.io/badge/API_Key-Auth-2563EB?style=for-the-badge&logo=keycdn&logoColor=white" />
</p>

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
