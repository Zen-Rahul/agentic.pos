using System.Security.Cryptography;
using System.Text;

namespace Agentic.POS.API.Middleware;

public sealed class ApiKeyMiddleware
{
    private const string ApiKeyHeader = "X-API-Key";

    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ApiKeyMiddleware> _logger;

    public ApiKeyMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<ApiKeyMiddleware> logger)
    {
        _next = next;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var expectedApiKey =
            _configuration["McpSecurity:ApiKey"];

        if (string.IsNullOrWhiteSpace(expectedApiKey))
        {
            _logger.LogCritical(
                "MCP API key is not configured.");

            context.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            return;
        }

        if (!context.Request.Headers.TryGetValue(
                ApiKeyHeader, out var suppliedApiKey))
        {
            await RejectRequest(context);
            return;
        }

        var providedKey = suppliedApiKey.ToString();

        if (string.IsNullOrWhiteSpace(providedKey) ||
            !IsValidApiKey(expectedApiKey, providedKey))
        {
            await RejectRequest(context);
            return;
        }

        await _next(context);
    }

    private static bool IsValidApiKey(
        string expected,
        string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);

        return expectedBytes.Length == providedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(
                   expectedBytes,
                   providedBytes);
    }

    private static async Task RejectRequest(
        HttpContext context)
    {
        context.Response.StatusCode =
            StatusCodes.Status401Unauthorized;

        context.Response.ContentType =
            "application/json";

        await context.Response.WriteAsJsonAsync(new
        {
            error = "Unauthorized",
            message = "A valid API key is required."
        });
    }
}
