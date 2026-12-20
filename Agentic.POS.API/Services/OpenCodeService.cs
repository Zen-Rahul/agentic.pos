
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Agentic.POS.API.Models;

namespace Agentic.POS.API.Services;

public sealed class OpenCodeService : IOpenCodeService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenCodeService> _logger;
    private readonly string? _agent;

    public OpenCodeService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<OpenCodeService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _agent = configuration["OpenCode:Agent"];

        var baseUrl = configuration["OpenCode:BaseUrl"]
            ?? throw new InvalidOperationException(
                "OpenCode:BaseUrl is missing.");

        var username = configuration["OpenCode:Username"]
            ?? "opencode";

        var password = configuration["OpenCode:Password"]
            ?? throw new InvalidOperationException(
                "OpenCode:Password is missing.");

        _httpClient.BaseAddress = new Uri(baseUrl);
        _httpClient.Timeout = TimeSpan.FromMinutes(5);

        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{username}:{password}"));

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", credentials);
    }

    public async Task<AgentResponse> ChatAsync(
        AgentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // 1. Create or reuse a valid session
            var sessionId = await EnsureSessionAsync(
                request.SessionId,
                cancellationToken);

            // 2. Submit prompt (send a structured text part; include agent when configured)
            var promptBody = new Dictionary<string, object?>();
            if (!string.IsNullOrWhiteSpace(_agent))
            {
                promptBody["agent"] = _agent;
            }

            promptBody["parts"] = new[]
            {
                new { type = "text", text = request.Message }
            };

            var promptResponse = await _httpClient.PostAsJsonAsync(
                $"/api/session/{sessionId}/prompt",
                promptBody,
                cancellationToken);

            if (promptResponse.StatusCode == HttpStatusCode.NotFound)
            {
                // The session was deleted after the validation check.
                promptResponse.Dispose();
                sessionId = await CreateSessionAsync(
                    null,
                    cancellationToken);

                promptResponse = await _httpClient.PostAsJsonAsync(
                    $"/api/session/{sessionId}/prompt",
                    promptBody,
                    cancellationToken);
            }

            await EnsureSuccessAsync(
                promptResponse,
                "Prompt submission",
                cancellationToken);

            // 3. Wait for agent execution to finish
            var waitResponse = await _httpClient.PostAsync(
                $"/api/experimental/session/{sessionId}/wait",
                null,
                cancellationToken);

            await EnsureSuccessAsync(
                waitResponse,
                "Agent execution wait",
                cancellationToken);

            // 4. Retrieve conversation messages
            var messages = await _httpClient.GetFromJsonAsync<JsonElement>(
                $"/api/session/{sessionId}/message",
                cancellationToken);

            // 5. Extract latest assistant response
            var reply = ExtractLatestAssistantMessage(messages, sessionId);

            return new AgentResponse
            {
                SessionId = sessionId,
                Reply = reply
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "OpenCode communication failed.");

            throw;
        }
    }

    private async Task<string> EnsureSessionAsync(
        string? requestedId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requestedId))
            return await CreateSessionAsync(null, cancellationToken);

        using var response = await _httpClient.GetAsync(
            $"/api/session/{requestedId}",
            cancellationToken);

        if (response.IsSuccessStatusCode)
            return requestedId;

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogWarning(
                "OpenCode session {SessionId} was not found; creating a new one.",
                requestedId);

            return await CreateSessionAsync(
                requestedId,
                cancellationToken);
        }

        await EnsureSuccessAsync(
            response,
            "Session lookup",
            cancellationToken);

        // Unreachable: EnsureSuccessAsync throws for non-success responses.
        return requestedId;
    }

    private async Task<string> CreateSessionAsync(
        string? id,
        CancellationToken cancellationToken)
    {
        // V2 returns an existing session unchanged when the same ID is supplied,
        // so recreating a deleted session with its old ID is safe.
        var response = await _httpClient.PostAsJsonAsync(
            "/api/session",
            new
            {
                id,
                title = "POS Assistant"
            },
            cancellationToken);

        await EnsureSuccessAsync(
            response,
            "Session creation",
            cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>(
            cancellationToken: cancellationToken);

        // V2 response may wrap the session in data.
        var session = result.TryGetProperty("data", out var data)
            ? data
            : result;

        if (!session.TryGetProperty("id", out var idValue))
        {
            throw new InvalidOperationException(
                "OpenCode did not return a session ID.");
        }

        return idValue.GetString()
            ?? throw new InvalidOperationException(
                "OpenCode returned an empty session ID.");
    }

    private async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var error = await response.Content.ReadAsStringAsync(
            cancellationToken);

        _logger.LogError(
            "OpenCode {Operation} failed. Status: {Status}. Response: {Error}",
            operation,
            (int)response.StatusCode,
            error);

        throw new HttpRequestException(
            $"OpenCode {operation} failed: " +
            $"{(int)response.StatusCode} - {error}");
    }

    private string ExtractLatestAssistantMessage(
        JsonElement messages,
        string sessionId)
    {
        // V2 may wrap the response in a data property.
        var items = messages.TryGetProperty("data", out var data)
            ? data
            : messages;

        if (items.ValueKind != JsonValueKind.Array)
        {
            _logger.LogWarning(
                "OpenCode session {SessionId} returned a non-array messages payload: {PayloadKind}",
                sessionId,
                items.ValueKind);
            return "No assistant response found.";
        }

        string? fallbackReason = null;

        foreach (var message in items.EnumerateArray().Reverse())
        {
            var role = TryGetRole(message);
            if (role != "assistant")
                continue;

            if (!message.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                fallbackReason ??= "Assistant message had no parts.";
                continue;
            }

            var textParts = parts.EnumerateArray()
                .Where(p =>
                    p.TryGetProperty("type", out var type) &&
                    string.Equals(type.GetString(), "text", StringComparison.OrdinalIgnoreCase))
                .Select(p =>
                    p.TryGetProperty("text", out var value)
                        ? value.GetString()
                        : null)
                .Where(s => !string.IsNullOrWhiteSpace(s));

            var reply = string.Join(Environment.NewLine, textParts);
            if (!string.IsNullOrWhiteSpace(reply))
                return reply;

            // No text content: capture why so the caller can diagnose the run.
            var partTypes = parts.EnumerateArray()
                .Select(p => p.TryGetProperty("type", out var t) ? t.GetString() : null)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var error = TryGetError(message);
            fallbackReason ??= error is not null
                ? $"Assistant finished with an error: {error}"
                : partTypes.Count > 0
                    ? $"The agent completed without a text response (message parts: {string.Join(", ", partTypes)})."
                    : "The agent completed without a text response.";
        }

        _logger.LogWarning(
            "OpenCode session {SessionId} completed without assistant text. Fallback reason: {Reason}. Message count: {Count}",
            sessionId,
            fallbackReason ?? "no assistant message found",
            items.GetArrayLength());

        return fallbackReason ?? "No assistant response found.";
    }

    private static string? TryGetRole(JsonElement message)
    {
        if (message.TryGetProperty("info", out var info) &&
            info.TryGetProperty("role", out var role))
        {
            return role.GetString();
        }

        if (message.TryGetProperty("role", out var topLevelRole))
        {
            return topLevelRole.GetString();
        }

        return null;
    }

    private static string? TryGetError(JsonElement message)
    {
        if (message.TryGetProperty("info", out var info))
        {
            if (info.TryGetProperty("error", out var err) &&
                err.ValueKind != JsonValueKind.Null &&
                err.ValueKind != JsonValueKind.Undefined)
            {
                return ExtractErrorText(err);
            }

            if (info.TryGetProperty("finish", out var finish) &&
                string.Equals(finish.GetString(), "error", StringComparison.OrdinalIgnoreCase))
            {
                return "finish=error";
            }
        }

        if (message.TryGetProperty("error", out var topLevelError) &&
            topLevelError.ValueKind != JsonValueKind.Null &&
            topLevelError.ValueKind != JsonValueKind.Undefined)
        {
            return ExtractErrorText(topLevelError);
        }

        return null;
    }

    private static string ExtractErrorText(JsonElement error)
    {
        if (error.ValueKind == JsonValueKind.String)
            return error.GetString() ?? "unknown error";

        if (error.ValueKind == JsonValueKind.Object)
        {
            if (error.TryGetProperty("message", out var message) &&
                message.ValueKind == JsonValueKind.String)
            {
                return message.GetString() ?? error.ToString();
            }

            if (error.TryGetProperty("name", out var name) &&
                name.ValueKind == JsonValueKind.String)
            {
                return name.GetString() ?? error.ToString();
            }
        }

        var text = error.ToString();
        return string.IsNullOrWhiteSpace(text) ? "unknown error" : text;
    }
}
