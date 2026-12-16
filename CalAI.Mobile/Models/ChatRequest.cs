using CalAI.Core.DTOs;

namespace CalAI.Mobile.Models;

public sealed record ChatRequest(IReadOnlyList<ChatMessage> Messages, string? UserProfileContext);
