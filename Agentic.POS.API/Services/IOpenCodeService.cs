using Agentic.POS.API.Models;

namespace Agentic.POS.API.Services;

public interface IOpenCodeService
{
    Task<AgentResponse> ChatAsync(
        AgentRequest request,
        CancellationToken cancellationToken);
}