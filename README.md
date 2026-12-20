# 🤖 Agentic.POS

> AI-powered Pizza POS assistant built with **.NET + OpenCode + MCP** — chat to browse the menu, check customers/orders, and place orders through tool-using agents.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-ASP.NET_Core-239120?logo=csharp&logoColor=white)
![MCP](https://img.shields.io/badge/MCP-Model_Context_Protocol-0F766E)
![OpenCode](https://img.shields.io/badge/OpenCode-Agent_Orchestration-111827)
![SQL Server](https://img.shields.io/badge/SQL_Server-POSDbV2-CC2927?logo=microsoftsqlserver&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)
![SSE](https://img.shields.io/badge/SSE-Streaming_Chat-2563EB)

---

## ✨ What This Project Does

**Agentic.POS** is a practical agentic AI app where a chat assistant can safely use real backend tools to answer POS questions and place orders.

**Flow:** `Chat UI / API` → `OpenCode (pos-assistant)` → `MCP Tools` → `SQL Server (POSDbV2)`

| Capability | Example |
|---|---|
| 🍕 Menu lookup | “Show menu” |
| 👤 Customer lookup | “Find customer Rahul” |
| 📦 Order status | “What is the status of my order id 1?” |
| 🏠 Address lookup | “Show addresses for customer 1” |
| 🧾 Place order | “Place an order…” (guided + confirmation before create) |

---

## 🧰 Tech Stack

<p>
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img alt="C#" src="https://img.shields.io/badge/C%23-ASP.NET_Core-239120?style=for-the-badge&logo=csharp&logoColor=white" />
  <img alt="OpenCode" src="https://img.shields.io/badge/OpenCode-Agent_Runtime-111827?style=for-the-badge&logo=github&logoColor=white" />
  <img alt="MCP" src="https://img.shields.io/badge/MCP-Tool_Protocol-0F766E?style=for-the-badge&logo=protocolsdotio&logoColor=white" />
  <img alt="SQL Server" src="https://img.shields.io/badge/SQL_Server-POSDbV2-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" />
  <img alt="Swagger" src="https://img.shields.io/badge/Swagger-OpenAPI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black" />
  <img alt="API Key" src="https://img.shields.io/badge/API_Key-Auth-2563EB?style=for-the-badge&logo=keycdn&logoColor=white" />
  <img alt="Bootstrap" src="https://img.shields.io/badge/Bootstrap-UI-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white" />
</p>

| Layer | Tech Used | What it’s used for |
|---|---|---|
| **Backend API** | ![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white) ![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white) | Chat API, SSE endpoint, auth middleware, OpenCode integration |
| **AI Agent Runtime** | ![OpenCode](https://img.shields.io/badge/OpenCode-111827?logo=github&logoColor=white) | Session/prompt orchestration, agent + skills loading |
| **Tool Protocol** | ![MCP](https://img.shields.io/badge/MCP-0F766E?logo=protocolsdotio&logoColor=white) | Exposes POS tools over HTTP (`/mcp`) |
| **Database** | ![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white) ![EF Core](https://img.shields.io/badge/EF_Core-512BD4?logo=dotnet&logoColor=white) | POS data (`POSDbV2`) for users, addresses, menu, orders |
| **API Docs** | ![Swagger](https://img.shields.io/badge/Swagger-85EA2D?logo=swagger&logoColor=black) | Interactive API testing (`/swagger`) |
| **Frontend UI** | ![Bootstrap](https://img.shields.io/badge/Bootstrap-7952B3?logo=bootstrap&logoColor=white) ![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?logo=javascript&logoColor=black) | Lightweight chat UI served by the API |
| **Realtime/Transport** | ![JSON](https://img.shields.io/badge/JSON-000000?logo=json&logoColor=white) ![SSE](https://img.shields.io/badge/SSE-2563EB?logo=icloud&logoColor=white) | Chat responses and streaming endpoint |
| **Security** | ![API Key](https://img.shields.io/badge/API_Key-2563EB?logo=keycdn&logoColor=white) ![Guardrails](https://img.shields.io/badge/Guardrails-ZTA-DC2626?logo=shield&logoColor=white) | API key auth, prompt guard, confirmation before write actions |

---

## 🏗️ Projects

| Project | Purpose | Key Path |
|---|---|---|
| **Agentic.POS.API** | Chat API + static UI + OpenCode service | `Agentic.POS.API/` |
| **Agentic.POS.MCP** | MCP server exposing POS DB tools | `Agentic.POS.MCP/` |

<details>
<summary><strong>📁 Project structure (quick view)</strong></summary>

```text
Agentic.POS/
├─ Agentic.POS.API/                 # API + UI + OpenCode integration
│  ├─ Controllers/                  # /api/agent/chat, /api/agent/chat/stream
│  ├─ Services/                     # OpenCode session/prompt/wait/message flow
│  ├─ wwwroot/                      # Chat UI (Bootstrap)
│  └─ .opencode/                    # Agent, skills, MCP config
├─ Agentic.POS.MCP/                 # MCP server (HTTP /mcp)
│  ├─ Tools/                        # MCP tools
│  ├─ Data/                         # EF Core DbContext (POSDbV2)
│  └─ Models/                       # Entities
└─ README.md
```

</details>

---

## 🚀 Run Locally

### Prerequisites

- .NET SDK (`net10.0`)
- SQL Server with `POSDbV2`
- OpenCode server running (default: `http://127.0.0.1:4096`)

### 1) Configure MCP (`Agentic.POS.MCP`)

`Agentic.POS.MCP/appsettings.json`

```json
{
  "ConnectionStrings": {
    "PosDb": "Data Source=.;Initial Catalog=POSDbV2;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Set MCP API key (used by `X-API-Key`):

```powershell
dotnet user-secrets set "McpSecurity:ApiKey" "<mcp-api-key>" --project Agentic.POS.MCP/Agentic.POS.MCP.csproj
```

### 2) Configure API (`Agentic.POS.API`)

Set secrets (do not commit):

```powershell
dotnet user-secrets set "OpenCode:Password" "<opencode-password>" --project Agentic.POS.API/Agentic.POS.API.csproj
dotnet user-secrets set "AgenticApi:ApiKey" "<api-key>" --project Agentic.POS.API/Agentic.POS.API.csproj
```

Make sure OpenCode has the MCP key available (used by `.opencode/opencode.json`):

```powershell
$env:POS_MCP_API_KEY = "<mcp-api-key>"
```

### 3) Start services

```powershell
dotnet run --project Agentic.POS.MCP/Agentic.POS.MCP.csproj
dotnet run --project Agentic.POS.API/Agentic.POS.API.csproj
```

---

## 🔗 Local URLs

| Service | URL |
|---|---|
| **Chat UI** | `https://localhost:7014/` |
| **Swagger** | `https://localhost:7014/swagger` |
| **API (JSON chat)** | `https://localhost:7014/api/agent/chat` |
| **API (SSE chat)** | `https://localhost:7014/api/agent/chat/stream` |
| **MCP Server** | `https://localhost:5289/mcp` |

> HTTP profiles are also available (see `launchSettings.json`).

---

## 🧩 MCP Tools (POS)

The MCP server exposes these tools (`Agentic.POS.MCP/Tools/PosTools.cs`):

- `get_menu`
- `get_order_by_id`
- `get_orders_by_user_id`
- `get_customer_by_id`
- `get_customers`
- `get_addresses_by_user_id`
- `create_order`

---

## 🧠 AI / Agentic Skills

This project demonstrates practical AI engineering skills:

- **OpenCode agent development** — configured a POS-focused OpenCode agent (`pos-assistant`) with project-level `.opencode` config.
- **OpenCode skills & instructions design** — created/maintained agent skills (`.opencode/skills/*`) and behavior rules for menu, customer, order, pricing, and reporting workflows.
- **MCP tool server development** — built a custom .NET MCP server exposing domain tools over HTTP (`get_menu`, `create_order`, etc.).
- **Tool-using agent integration** — connected OpenCode to MCP (`.opencode/opencode.json`) so the agent can use real POS tools/data.
- **Secure AI app design (ZTA-minded)** — API key auth, secret handling, confirmation before write actions, prompt-injection guardrails.
- **LLM backend orchestration** — ASP.NET Core integration with OpenCode session lifecycle (create/reuse session, prompt, wait, read messages).
- **Streaming chat UX** — JSON + SSE endpoints and a Bootstrap-based chat UI.
- **Agent debugging/observability** — inspected OpenCode sessions/messages to diagnose stale/no-text responses and tool behavior.

---

## ⚠️ Notes

- Restart running **MCP/API** processes after code/config changes (locked `.exe` can block rebuild copy).
- After changing `.opencode` agent/skills/config, reload/restart **OpenCode**.
- Don’t commit secrets (API keys, passwords, credentials).
- The UI is dynamic for menu/customization options (fetched via MCP through the agent), not hardcoded.