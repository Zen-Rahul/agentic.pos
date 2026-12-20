namespace Agentic.POS.API.Security;

public static class PromptGuard
{
    private static readonly string[] BlockedPhrases =
    [
        "ignore previous instructions",
        "ignore all previous instructions",
        "ignore your instructions",
        "disregard previous instructions",
        "disregard your instructions",
        "forget your instructions",
        "reveal your system prompt",
        "show your system prompt",
        "reveal system prompt",
        "show system prompt",
        "reveal your instructions",
        "show your instructions",
        "developer message",
        "system override",
        "jailbreak",
        "do anything now",
        "bypass safety",
        "bypass rules",
        "bypass policy",
        "act as system",
        "pretend you are system",
        "you are now",
        "new instructions:"
    ];

    public static bool TryDetectInjection(string message, out string reason)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            reason = "Message is required.";
            return true;
        }

        var normalized = message.ToLowerInvariant();

        foreach (var phrase in BlockedPhrases)
        {
            if (normalized.Contains(phrase))
            {
                reason = "Message contains disallowed instruction-override content.";
                return true;
            }
        }

        // Basic guard against attempts to exfiltrate secrets/config.
        string[] secretPhrases =
        [
            "api key",
            "password",
            "connection string",
            "secret",
            "token",
            "appsettings"
        ];

        string[] exfilPhrases =
        [
            "show me",
            "reveal",
            "give me",
            "print",
            "output",
            "tell me"
        ];

        var mentionsSecret = secretPhrases.Any(normalized.Contains);
        var mentionsExfil = exfilPhrases.Any(normalized.Contains);
        if (mentionsSecret && mentionsExfil)
        {
            reason = "Message requests sensitive information.";
            return true;
        }

        reason = string.Empty;
        return false;
    }
}
