# Agentic.POS.MCP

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
