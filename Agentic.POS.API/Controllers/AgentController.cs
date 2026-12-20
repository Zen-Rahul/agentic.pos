using System.Text.Json;
using Agentic.POS.API.Models;
using Agentic.POS.API.Security;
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

        if (PromptGuard.TryDetectInjection(request.Message, out var reason))
        {
            return BadRequest(new { message = reason });
        }

        var response = await openCodeService.ChatAsync(
            request,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("chat/stream")]
    public async Task ChatStream(
        [FromBody] AgentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsJsonAsync(new { message = "Message is required." }, cancellationToken);
            return;
        }

        if (request.Message.Length > 10000)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsJsonAsync(new { message = "Message is too long." }, cancellationToken);
            return;
        }

        if (PromptGuard.TryDetectInjection(request.Message, out var reason))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            await Response.WriteAsJsonAsync(new { message = reason }, cancellationToken);
            return;
        }

        Response.Headers.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers.Append("X-Accel-Buffering", "no");

        await Response.WriteAsync("event: status\ndata: {\"status\":\"started\"}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);

        try
        {
            var response = await openCodeService.ChatAsync(request, cancellationToken);
            var payload = JsonSerializer.Serialize(response);

            await Response.WriteAsync($"event: message\ndata: {payload}\n\n", cancellationToken);
            await Response.WriteAsync("event: done\ndata: {}\n\n", cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Client disconnected.
        }
        catch (Exception ex)
        {
            var error = JsonSerializer.Serialize(new { message = "Chat failed.", detail = ex.Message });
            await Response.WriteAsync($"event: error\ndata: {error}\n\n", cancellationToken);
        }

        await Response.Body.FlushAsync(cancellationToken);
    }
}
