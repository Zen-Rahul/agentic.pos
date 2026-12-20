# Agentic.POS

Agentic POS is a small .NET solution for a pizza POS assistant. It combines:

- **`Agentic.POS.API`** — ASP.NET Core API + lightweight chat UI. Forwards chat requests to OpenCode and returns assistant replies (JSON + SSE endpoint).
- **`Agentic.POS.MCP`** — MCP (Model Context Protocol) server exposing POS data/actions as tools over HTTP (`/mcp`) backed by SQL Server (`POSDbV2`).

The intended flow is: **UI/API → OpenCode (`pos-assistant`) → POS MCP tools → POSDbV2**.

## Projects

| Project | Purpose |
|---|---|
| `Agentic.POS.API` | Chat API (`/api/agent/chat`, `/api/agent/chat/stream`), static UI (`/`), OpenCode integration |
| `Agentic.POS.MCP` | MCP server with POS tools (menu, customers, addresses, orders, create order) |

## Prerequisites

- .NET SDK (project targets `net10.0`)
- SQL Server with `POSDbV2` available (connection configured in `Agentic.POS.MCP/appsettings.json`)
- OpenCode server running (default `http://127.0.0.1:4096`)
- OpenCode configured with access to the POS MCP server (see `Agentic.POS.API/.opencode/opencode.json`)

## Configuration

### MCP server (`Agentic.POS.MCP`)

`Agentic.POS.MCP/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "PosDb": "Data Source=.;Initial Catalog=POSDbV2;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Set MCP API key (used by middleware/header `X-API-Key`):

```powershell
dotnet user-secrets set "McpSecurity:ApiKey" "<mcp-api-key>" --project Agentic.POS.MCP/Agentic.POS.MCP.csproj
```

### API (`Agentic.POS.API`)

`Agentic.POS.API/appsettings.json` contains OpenCode settings (BaseUrl/Agent/Model/Directory).  
Set secrets (do not commit):

```powershell
dotnet user-secrets set "OpenCode:Password" "<opencode-password>" --project Agentic.POS.API/Agentic.POS.API.csproj
dotnet user-secrets set "AgenticApi:ApiKey" "<api-key>" --project Agentic.POS.API/Agentic.POS.API.csproj
```

The OpenCode MCP config for this API is in `Agentic.POS.API/.opencode/opencode.json` and expects:

```powershell
$env:POS_MCP_API_KEY = "<mcp-api-key>"
```

## Run locally

Start MCP server:

```powershell
dotnet run --project Agentic.POS.MCP/Agentic.POS.MCP.csproj
```

Start API:

```powershell
dotnet run --project Agentic.POS.API/Agentic.POS.API.csproj
```

Default local URLs (from launch settings):

- API/UI: `https://localhost:7014/` (or `http://localhost:5162/`)
- Swagger: `https://localhost:7014/swagger`
- MCP: `https://localhost:5289/mcp` (HTTP profile also available)

## UI

Open the API root URL (`/`) for the chat UI. Enter the API key (`X-API-Key`) in the UI, then chat.

Examples:
- `Show menu`
- `What is the status of my order id 1?`
- `Show addresses for customer 1`
- `Place an order` (agent guides step-by-step; order creation requires confirmation)

## MCP tools (POS)

Current tools (`Agentic.POS.MCP/Tools/PosTools.cs`):

- `get_menu`
- `get_order_by_id`
- `get_orders_by_user_id`
- `get_customer_by_id`
- `get_customers`
- `get_addresses_by_user_id`
- `create_order`

## AI / Agentic Skills

This project showcases practical AI engineering skills:

- **MCP (Model Context Protocol) server design** — built a custom .NET MCP server exposing domain tools (`get_menu`, `get_orders_by_user_id`, `create_order`, etc.) over HTTP.
- **Tool-using AI agent integration** — connected an OpenCode agent (`pos-assistant`) to MCP tools for real POS data lookup and order creation.
- **Agent configuration & prompt design** — structured `.opencode` agent/skills for domain workflows (menu lookup, order status, guided order placement).
- **Secure agent/API design (ZTA-minded)** — API key auth, no secret leakage, confirmation before write actions, and prompt-injection guardrails (input filtering + agent rules).
- **LLM app backend integration** — ASP.NET Core service layer that manages OpenCode sessions, prompt submission, wait/poll, and response extraction.
- **Streaming & chat UX** — JSON chat API plus SSE endpoint and a lightweight Bootstrap chat UI for order workflows.
- **Debugging agent systems** — session/message inspection via OpenCode API to diagnose tool usage, stale replies, and no-text model turns.

## Notes

- Restart the running MCP/API processes after code/config changes (locked `exe` can prevent output copy during build).
- After `.opencode` agent/skill/config changes, reload/restart OpenCode.
- Do not commit secrets (API keys, passwords, connection strings with credentials).
- The chat UI sends requests to the POS API; the POS API uses OpenCode, and OpenCode uses MCP tools for POS data/actions.