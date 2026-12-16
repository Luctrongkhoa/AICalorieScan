using CalAI.API.Contracts;
using CalAI.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalAI.API.Controllers;

/// <summary>
/// Provides streaming chat endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/chat")]
public sealed class ChatController(GeminiChatStreamingService chatStreamingService) : ControllerBase
{
    /// <summary>
    /// Streams a nutrition coaching response as Server-Sent Events.
    /// </summary>
    [HttpPost("message")]
    public async Task Message(ChatRequest request, CancellationToken cancellationToken)
    {
        await chatStreamingService.StreamAsync(request, Response, cancellationToken);
    }
}
