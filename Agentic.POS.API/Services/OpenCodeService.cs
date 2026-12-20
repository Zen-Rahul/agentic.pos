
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
    private readonly string? _model;
    private readonly string? _directory;

    public OpenCodeService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<OpenCodeService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _agent = configuration["OpenCode:Agent"];
        _model = configuration["OpenCode:Model"];
        _directory = configuration["OpenCode:Directory"];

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
            var sessionId = await EnsureSessionAsync(request.SessionId, cancellationToken);

            var promptBody = new { text = request.Message };

            using (var promptResponse = await SendPromptAsync(sessionId, promptBody, cancellationToken))
            {
                if (promptResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    // Session was deleted after validation; recreate and retry once.
                    sessionId = await CreateSessionAsync(null, cancellationToken);

                    using var retryResponse = await SendPromptAsync(sessionId, promptBody, cancellationToken);
                    await EnsureSuccessAsync(retryResponse, "Prompt submission", cancellationToken);
                }
                else
                {
                    await EnsureSuccessAsync(promptResponse, "Prompt submission", cancellationToken);
                }
            }

            using (var waitResponse = await _httpClient.PostAsync(
                $"/api/experimental/session/{sessionId}/wait",
                content: null,
                cancellationToken))
            {
                await EnsureSuccessAsync(waitResponse, "Agent execution wait", cancellationToken);
            }

            var messages = await _httpClient.GetFromJsonAsync<JsonElement>(
                $"/api/session/{sessionId}/message",
                cancellationToken);

            var reply = ExtractLatestAssistantMessage(messages, sessionId);
            for (var attempt = 0; attempt < 3 && IsNoAssistantTextReply(reply); attempt++)
            {
                await Task.Delay(1000, cancellationToken);
                messages = await _httpClient.GetFromJsonAsync<JsonElement>(
                    $"/api/session/{sessionId}/message",
                    cancellationToken);
                reply = ExtractLatestAssistantMessage(messages, sessionId);
            }

            return new AgentResponse
            {
                SessionId = sessionId,
                Reply = reply
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenCode communication failed for session {SessionId}.", request.SessionId);
            throw;
        }
    }

    private Task<HttpResponseMessage> SendPromptAsync(
        string sessionId,
        object promptBody,
        CancellationToken cancellationToken)
    {
        return _httpClient.PostAsJsonAsync(
            $"/api/session/{sessionId}/prompt",
            promptBody,
            cancellationToken);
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
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(
                cancellationToken: cancellationToken);

            var session = body.TryGetProperty("data", out var data)
                ? data
                : body;

            if (SessionMatchesConfiguration(session))
                return requestedId;

            _logger.LogWarning(
                "OpenCode session {SessionId} does not match the configured agent/model/directory; creating a new session.",
                requestedId);

            return await CreateSessionAsync(null, cancellationToken);
        }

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

    private bool SessionMatchesConfiguration(JsonElement session)
    {
        if (session.ValueKind != JsonValueKind.Object)
            return false;

        if (!string.IsNullOrWhiteSpace(_directory))
        {
            if (!session.TryGetProperty("location", out var location) ||
                !location.TryGetProperty("directory", out var directory) ||
                !PathsEqual(directory.GetString(), _directory))
            {
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(_agent))
        {
            if (!session.TryGetProperty("agent", out var agent) ||
                !string.Equals(agent.GetString(), _agent, StringComparison.Ordinal))
            {
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(_model))
        {
            var expected = ParseModelReference(_model);

            if (expected is null ||
                !session.TryGetProperty("model", out var model) ||
                !TryGetString(model, "providerID", out var providerId) ||
                !TryGetString(model, "id", out var modelId) ||
                !string.Equals(providerId, expected.Value.ProviderId, StringComparison.Ordinal) ||
                !string.Equals(modelId, expected.Value.Id, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryGetString(
        JsonElement parent,
        string propertyName,
        out string? value)
    {
        if (parent.ValueKind == JsonValueKind.Object &&
            parent.TryGetProperty(propertyName, out var property) &&
            property.ValueKind == JsonValueKind.String)
        {
            value = property.GetString();
            return !string.IsNullOrWhiteSpace(value);
        }

        value = null;
        return false;
    }

    private static bool PathsEqual(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            return false;

        try
        {
            var normalizedLeft = Path.TrimEndingDirectorySeparator(Path.GetFullPath(left));
            var normalizedRight = Path.TrimEndingDirectorySeparator(Path.GetFullPath(right));

            return string.Equals(
                normalizedLeft,
                normalizedRight,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static (string ProviderId, string Id)? ParseModelReference(string model)
    {
        var separator = model.IndexOf('/');
        if (separator <= 0 || separator == model.Length - 1)
        {
            throw new InvalidOperationException(
                "OpenCode:Model must be in providerID/modelID format.");
        }

        return (model[..separator], model[(separator + 1)..]);
    }

    private async Task<string> CreateSessionAsync(
        string? id,
        CancellationToken cancellationToken)
    {
        // V2 returns an existing session unchanged when the same ID is supplied,
        // so recreating a deleted session with its old ID is safe.
        var body = new Dictionary<string, object?>
        {
            ["id"] = id,
            ["title"] = "POS Assistant"
        };

        if (!string.IsNullOrWhiteSpace(_agent))
        {
            body["agent"] = _agent;
        }

        if (!string.IsNullOrWhiteSpace(_model))
        {
            var parsedModel = ParseModelReference(_model);
            body["model"] = new
            {
                providerID = parsedModel!.Value.ProviderId,
                id = parsedModel.Value.Id
            };
        }

        if (!string.IsNullOrWhiteSpace(_directory))
        {
            body["location"] = new { directory = _directory };
        }

        using var response = await _httpClient.PostAsJsonAsync(
            "/api/session",
            body,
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
        // V2 may wrap the response in a data property; be tolerant of common shapes.
        var items = TryGetMessagesArray(messages);

        if (items is null || items.Value.ValueKind != JsonValueKind.Array)
        {
            var payloadKind = items?.ValueKind ?? messages.ValueKind;
            var keys = messages.ValueKind == JsonValueKind.Object
                ? string.Join(", ", messages.EnumerateObject().Select(p => p.Name))
                : "(not an object)";

            _logger.LogWarning(
                "OpenCode session {SessionId} returned an unexpected messages payload. Kind: {PayloadKind}. Keys: {Keys}",
                sessionId,
                payloadKind,
                keys);

            return $"No assistant response found (unexpected messages payload kind: {payloadKind}; keys: {keys}).";
        }

        var array = items.Value;
        string? fallbackReason = null;
        var seenRoles = new List<string?>();
        // Prefer latest assistant message by timestamp (message array order is not reliable).
        var candidates = array.EnumerateArray()
            .Where(m => string.Equals(TryGetRole(m), "assistant", StringComparison.OrdinalIgnoreCase))
            .Select(m => new { Message = m, Time = GetMessageTime(m) })
            .OrderByDescending(x => x.Time)
            .ThenByDescending(x => 0)
            .ToList();

        foreach (var candidate in candidates)
        {
            var message = candidate.Message;
            var role = TryGetRole(message);
            seenRoles.Add(role);

            if (!string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase))
                continue;

            // Some payloads expose assistant text directly.
            if (message.TryGetProperty("text", out var directText) &&
                directText.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(directText.GetString()))
            {
                return directText.GetString()!;
            }

            var parts = TryGetMessageParts(message);
            if (parts is null || parts.Value.ValueKind != JsonValueKind.Array)
            {
                if (message.TryGetProperty("content", out var content) &&
                    content.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(content.GetString()))
                {
                    return content.GetString()!;
                }

                var error = TryGetError(message);
                fallbackReason ??= error is not null
                    ? $"Assistant finished with an error: {error}"
                    : "Assistant message had no parts/content.";
                continue;
            }

            var textParts = parts.Value.EnumerateArray()
                .Where(p =>
                    p.TryGetProperty("type", out var type) &&
                    IsTextPartType(type.GetString()))
                .Select(p =>
                    p.TryGetProperty("text", out var value)
                        ? value.GetString()
                        : null)
                .Where(s => !string.IsNullOrWhiteSpace(s));

            var reply = string.Join(Environment.NewLine, textParts);
            if (!string.IsNullOrWhiteSpace(reply))
                return reply;

            // Content arrays may also contain plain strings in some shapes.
            var stringParts = parts.Value.EnumerateArray()
                .Where(p => p.ValueKind == JsonValueKind.String)
                .Select(p => p.GetString())
                .Where(s => !string.IsNullOrWhiteSpace(s));

            var stringReply = string.Join(Environment.NewLine, stringParts);
            if (!string.IsNullOrWhiteSpace(stringReply))
                return stringReply;

            // No text content: capture why so the caller can diagnose the run.
            var partTypes = parts.Value.EnumerateArray()
                .Select(p => p.TryGetProperty("type", out var t) ? t.GetString() : null)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var messageError = TryGetError(message);
            fallbackReason ??= messageError is not null
                ? $"Assistant finished with an error: {messageError}"
                : partTypes.Count > 0
                    ? $"The agent completed without a text response (message parts: {string.Join(", ", partTypes)})."
                    : "The agent completed without a text response.";
        }

        // If no assistant message was found/usable, surface any explicit error from the session.
        if (fallbackReason is null)
        {
            foreach (var message in array.EnumerateArray().Reverse())
            {
                var error = TryGetError(message);
                if (!string.IsNullOrWhiteSpace(error))
                {
                    fallbackReason = $"Session ended with an error: {error}";
                    break;
                }
            }
        }

        var rolesSummary = seenRoles.Count == 0
            ? "none"
            : string.Join(", ", seenRoles.Select(r => string.IsNullOrWhiteSpace(r) ? "(missing)" : r));

        _logger.LogWarning(
            "OpenCode session {SessionId} completed without assistant text. Fallback reason: {Reason}. Message count: {Count}. Roles seen: {Roles}",
            sessionId,
            fallbackReason ?? "no assistant message found",
            array.GetArrayLength(),
            rolesSummary);

        return fallbackReason
            ?? $"No assistant response found (messages: {array.GetArrayLength()}; roles seen: {rolesSummary}).";
    }

    private static bool IsNoAssistantTextReply(string reply) =>
        reply.StartsWith("No assistant text response was produced for the latest message.", StringComparison.Ordinal);

    private static bool LatestUserTurnHasNoAssistantText(JsonElement array)
    {
        bool foundAssistantText = false;

        foreach (var message in array.EnumerateArray().Reverse())
        {
            var role = TryGetRole(message);
            if (string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase))
            {
                if (MessageHasText(message))
                {
                    foundAssistantText = true;
                    break;
                }

                // Tool-only/empty assistant message; keep scanning.
                continue;
            }

            if (string.Equals(role, "user", StringComparison.OrdinalIgnoreCase))
            {
                return !foundAssistantText;
            }
        }

        return false;
    }

    private static bool MessageHasText(JsonElement message)
    {
        if (message.TryGetProperty("text", out var directText) &&
            directText.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(directText.GetString()))
        {
            return true;
        }

        if (message.TryGetProperty("content", out var content) &&
            content.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(content.GetString()))
        {
            return true;
        }

        var parts = TryGetMessageParts(message);
        if (parts is not null && parts.Value.ValueKind == JsonValueKind.Array)
        {
            foreach (var part in parts.Value.EnumerateArray())
            {
                if (part.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(part.GetString()))
                    return true;

                if (part.TryGetProperty("type", out var type) &&
                    IsTextPartType(type.GetString()) &&
                    part.TryGetProperty("text", out var text) &&
                    text.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(text.GetString()))
                {
                    return true;
                }
            }
        }

        return false;
    }


    private static long GetMessageTime(JsonElement message)
    {
        if (message.TryGetProperty("time", out var time) && time.ValueKind == JsonValueKind.Object)
        {
            if (time.TryGetProperty("completed", out var completed) && completed.TryGetInt64(out var c))
                return c;
            if (time.TryGetProperty("created", out var created) && created.TryGetInt64(out var cr))
                return cr;
        }

        if (message.TryGetProperty("info", out var info) &&
            info.ValueKind == JsonValueKind.Object &&
            info.TryGetProperty("time", out var infoTime) &&
            infoTime.ValueKind == JsonValueKind.Object)
        {
            if (infoTime.TryGetProperty("completed", out var completed) && completed.TryGetInt64(out var c))
                return c;
            if (infoTime.TryGetProperty("created", out var created) && created.TryGetInt64(out var cr))
                return cr;
        }

        return 0;
    }
    private static JsonElement? TryGetMessagesArray(JsonElement messages)
    {
        if (messages.ValueKind == JsonValueKind.Array)
            return messages;

        if (messages.ValueKind != JsonValueKind.Object)
            return null;

        if (messages.TryGetProperty("data", out var data))
        {
            if (data.ValueKind == JsonValueKind.Array)
                return data;

            if (data.ValueKind == JsonValueKind.Object &&
                data.TryGetProperty("messages", out var nestedMessages) &&
                nestedMessages.ValueKind == JsonValueKind.Array)
            {
                return nestedMessages;
            }
        }

        if (messages.TryGetProperty("messages", out var topLevelMessages) &&
            topLevelMessages.ValueKind == JsonValueKind.Array)
        {
            return topLevelMessages;
        }

        if (messages.TryGetProperty("items", out var items) &&
            items.ValueKind == JsonValueKind.Array)
        {
            return items;
        }

        return null;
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

        // Some OpenCode message payloads use "type" (e.g. "assistant", "user", "system").
        if (message.TryGetProperty("type", out var type))
        {
            return type.GetString();
        }

        return null;
    }

    private static JsonElement? TryGetMessageParts(JsonElement message)
    {
        if (message.TryGetProperty("parts", out var parts) &&
            parts.ValueKind == JsonValueKind.Array)
        {
            return parts;
        }

        // Some message payloads expose text as a plain field.
        if (message.TryGetProperty("text", out var text) &&
            text.ValueKind == JsonValueKind.String)
        {
            return null;
        }

        // Some payloads expose content as an array of parts/blocks.
        if (message.TryGetProperty("content", out var content))
        {
            if (content.ValueKind == JsonValueKind.Array)
                return content;

            if (content.ValueKind == JsonValueKind.String)
            {
                // Represent as a synthetic single text part by handling in caller via fallback path.
                return null;
            }
        }

        return null;
    }

    private static bool IsTextPartType(string? type)
    {
        return string.Equals(type, "text", StringComparison.OrdinalIgnoreCase)
            || string.Equals(type, "output_text", StringComparison.OrdinalIgnoreCase)
            || string.Equals(type, "input_text", StringComparison.OrdinalIgnoreCase);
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

        if (message.TryGetProperty("finish", out var topLevelFinish) &&
            string.Equals(topLevelFinish.GetString(), "error", StringComparison.OrdinalIgnoreCase))
        {
            // Try to include a nested error if present.
            if (message.TryGetProperty("error", out var nested) &&
                nested.ValueKind != JsonValueKind.Null &&
                nested.ValueKind != JsonValueKind.Undefined)
            {
                return ExtractErrorText(nested);
            }

            return "finish=error";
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
