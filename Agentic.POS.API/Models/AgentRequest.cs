namespace Agentic.POS.API.Models;

public sealed class AgentRequest
{
    public string Message { get; set; } = string.Empty;

    public string? SessionId { get; set; }
}
