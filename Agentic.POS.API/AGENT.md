# AGENT.md — Agentic.POS.API

Guidance for coding agents working in this project.

## Purpose

ASP.NET Core API that proxies chat requests to an OpenCode server. OpenCode uses the local `pos-assistant` agent and POS MCP tools to answer POS questions.

## Key files

- `Program.cs` — DI, Swagger, HTTP client registration, middleware pipeline
- `Controllers/AgentController.cs` — chat endpoints (`/api/agent/chat`, `/api/agent/chat/stream`)
- `Services/OpenCodeService.cs` — OpenCode session/prompt/wait/message flow
- `Services/IOpenCodeService.cs` — service contract
- `Models/AgentRequest.cs`, `Models/AgentResponse.cs` — API DTOs
- `Middleware/ApiKeyMiddleware.cs` — API key auth (`X-API-Key`, `AgenticApi:ApiKey`)
- `.opencode/opencode.json` — OpenCode MCP config
- `.opencode/agents/pos-assistant.md` — agent instructions
- `appsettings.json` — OpenCode base URL/agent/model/directory

## Conventions

- Keep controller thin; put OpenCode interaction in `OpenCodeService`.
- Dispose `HttpResponseMessage`s and propagate `CancellationToken`.
- Do not leak secrets in logs/responses (OpenCode password, API keys).
- Preserve session reuse behavior unless changing intentionally.
- Keep endpoints backward-compatible (`/api/agent/chat` response shape).

## OpenCode flow (current)

1. Ensure/reuse session (`/api/session/{id}` or create `/api/session`)
2. Submit prompt (`/api/session/{id}/prompt`)
3. Wait for completion (`/api/experimental/session/{id}/wait`)
4. Read messages (`/api/session/{id}/message`) and extract latest assistant text

## Build

```powershell
dotnet build Agentic.POS.API/Agentic.POS.API.csproj
```
