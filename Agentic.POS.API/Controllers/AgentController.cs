using Agentic.POS.API.Models;
using Agentic.POS.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace Agentic.POS.API.Controllers;

[ApiController]
[Route("api/agent")]
public sealed class AgentController(IOpenCodeService openCodeService) : ControllerBase
{
    [HttpPost("chat")]
    public async Task<IActionResult> Chat(
        [FromBody] AgentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new
            {
                message = "Message is required."
            });
        }

        if (request.Message.Length > 10000)
        {
            return BadRequest(new
            {
                message = "Message is too long."
            });
        }

        var response = await openCodeService.ChatAsync(
            request,
            cancellationToken);

        return Ok(response);
    }
}
