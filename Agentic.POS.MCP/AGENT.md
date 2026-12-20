# AGENT.md — Agentic.POS.MCP

Guidance for coding agents working in this project.

## Purpose

ASP.NET Core MCP server that exposes POS database data as MCP tools over HTTP (`/mcp`).

## Key files

- `Program.cs` — app setup (DbContext, MCP server, API key middleware, `/mcp` mapping)
- `Tools/PosTools.cs` — MCP tool definitions (`[McpServerToolType]` / `[McpServerTool]`)
- `Data/PosDbContext.cs` — EF Core DbContext (POSDbV2 schema)
- `Models/` — EF entities (`User`, `Address`, `Order`, `OrderItem`, `OrderItemCustomization`, `CustomizationOption`, `Pizza`)
- `Middleware/ApiKeyMiddleware.cs` — `X-API-Key` auth for `/mcp`
- `appsettings.json` — DB connection string

## Conventions

- Keep tool names/descriptions clear; descriptions are shown to LLM clients.
- Return small, shaped DTOs (anonymous objects) instead of EF entities to avoid cycles/leaks.
- Use `IDbContextFactory<PosDbContext>` and `AsNoTracking()` for read tools.
- Validate inputs and keep queries bounded where appropriate.
- Do not expose secrets; API key is read from `McpSecurity:ApiKey`.
- Do not hand-edit `bin/` or `obj/`.

## Adding a tool

1. Add a method to `Tools/PosTools.cs`.
2. Annotate with `[McpServerTool]` and `[Description("...")]`.
3. Add `[Description]` to parameters.
4. Build: `dotnet build Agentic.POS.MCP/Agentic.POS.MCP.csproj`
5. Restart the running MCP server to load new tools.

## Build

```powershell
dotnet build Agentic.POS.MCP/Agentic.POS.MCP.csproj
```
