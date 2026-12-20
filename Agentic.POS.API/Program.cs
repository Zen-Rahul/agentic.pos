
using Agentic.POS.API.Middleware;
using Agentic.POS.API.Services;
using Microsoft.OpenApi;
using Microsoft.OpenApi;
using System.Net.Http.Headers;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "POS Agentic API",
        Version = "v1",
        Description = "AI-powered Pizza POS Assistant API using OpenCode and MCP."
    });

    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "Enter your Agentic API key.",
        Name = "X-API-Key",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });

    options.AddSecurityRequirement(document =>
        new Microsoft.OpenApi.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.OpenApiSecuritySchemeReference(
                    "ApiKey", document),
                new List<string>()
            }
        });
});
// OpenCode HTTP client
builder.Services.AddHttpClient<IOpenCodeService, OpenCodeService>(
    (services, client) =>
    {
        var configuration =
            services.GetRequiredService<IConfiguration>();

        var baseUrl =
            configuration["OpenCode:BaseUrl"]
            ?? throw new InvalidOperationException(
                "OpenCode BaseUrl is missing.");

        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromMinutes(5);

        var username =
            configuration["OpenCode:Username"] ?? "opencode";

        var password =
            configuration["OpenCode:Password"]
            ?? throw new InvalidOperationException(
                "OpenCode Password is missing.");

        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{username}:{password}"));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", credentials);
    });

var app = builder.Build();

// Swagger
app.UseSwagger();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/swagger/v1/swagger.json",
        "POS Agentic API v1");

    options.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();

// API Key authentication
app.UseMiddleware<ApiKeyMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();
