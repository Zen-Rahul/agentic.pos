
using Agentic.POS.MCP.Data;
using Agentic.POS.MCP.Middleware;
using Agentic.POS.MCP.Tools;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Database configuration
builder.Services.AddDbContextFactory<PosDbContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("PosDb"));
});

// 2. Register MCP tools
builder.Services.AddSingleton<PosTools>();

// 3. Configure MCP Server with HTTP transport
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// 4. Build application
var app = builder.Build();

// 5. Enforce HTTPS
app.UseHttpsRedirection();

// 6. API Key authentication middleware
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/mcp"),
    branch =>
    {
        branch.UseMiddleware<ApiKeyMiddleware>();
    });

// 7. Map MCP endpoint
app.MapMcp("/mcp");

// 8. Start server
await app.RunAsync();
