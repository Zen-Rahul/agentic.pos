# Agentic.POS.MCP

<p>
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img alt="C#" src="https://img.shields.io/badge/C%23-ASP.NET_Core-239120?style=for-the-badge&logo=csharp&logoColor=white" />
  <img alt="MCP" src="https://img.shields.io/badge/MCP-Server-0F766E?style=for-the-badge&logo=protocolsdotio&logoColor=white" />
  <img alt="SQL Server" src="https://img.shields.io/badge/SQL_Server-POSDbV2-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" />
  <img alt="EF Core" src="https://img.shields.io/badge/EF_Core-ORM-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img alt="API Key" src="https://img.shields.io/badge/API_Key-Auth-2563EB?style=for-the-badge&logo=keycdn&logoColor=white" />
</p>

MCP (Model Context Protocol) server for the Agentic POS system. Exposes POS data as MCP tools over HTTP for use by OpenCode/agents.

## What it provides

MCP tools (see `Tools/PosTools.cs`):

- `get_menu` — list active pizzas and customization options
- `get_order_by_id` — get an order with address, items, pizza details, and customizations
- `get_orders_by_user_id` — list orders for a customer
- `get_customer_by_id` — get a customer by ID (including addresses)
- `get_customers` — list customers, optional `search` by name/email
- `get_addresses_by_user_id` — list addresses for a customer
- `create_order` — create an order (validates user/address/items and calculates total from DB prices)

## Tech stack

- .NET (`net10.0`)
- ASP.NET Core MCP server (`ModelContextProtocol.AspNetCore`)
- EF Core + SQL Server (`PosDb`)

## Configuration

`appsettings.json`:

```json
{
  "ConnectionStrings": {
    "PosDb": "Data Source=.;Initial Catalog=POSDbV2;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

API key auth (middleware: `Middleware/ApiKeyMiddleware.cs`):
- Header: `X-API-Key`
- Config key: `McpSecurity:ApiKey` (set via appsettings/user-secrets/env)

## Run locally

```powershell
dotnet run --project Agentic.POS.MCP/Agentic.POS.MCP.csproj
```

Launch profiles (`Properties/launchSettings.json`):
- HTTPS: `https://localhost:5289` (and `http://localhost:6002`)
- HTTP: `http://localhost:6002`

MCP endpoint: `/mcp` (e.g. `https://localhost:5289/mcp`).

## OpenCode MCP config (client)

```json
{
  "mcp": {
    "servers": {
      "pos": {
        "type": "remote",
        "url": "https://localhost:5289/mcp",
        "oauth": false,
        "headers": {
          "X-API-Key": "{env:POS_MCP_API_KEY}"
        }
      }
    }
  }
}
```

## Notes

- If the server is already running, rebuild may fail to copy the locked exe; stop the running process and rebuild.
- Do not commit secrets (API keys, real connection strings).
