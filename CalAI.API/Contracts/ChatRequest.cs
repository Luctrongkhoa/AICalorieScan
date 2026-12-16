using CalAI.Core.DTOs;

namespace CalAI.API.Contracts;

/// <summary>
/// Represents a chat request with conversation history and optional profile context.
/// </summary>
/// <param name="Messages">The conversation history to send to the assistant.</param>
/// <param name="UserProfileContext">Optional user profile context supplied by the client.</param>
public sealed record ChatRequest(IReadOnlyList<ChatMessage> Messages, string? UserProfileContext);
