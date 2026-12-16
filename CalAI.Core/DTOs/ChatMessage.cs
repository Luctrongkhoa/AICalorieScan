namespace CalAI.Core.DTOs;

/// <summary>
/// Represents a chat message exchanged between a user and the assistant.
/// </summary>
/// <param name="Role">The role of the message author.</param>
/// <param name="Content">The message content.</param>
/// <param name="Timestamp">The UTC date and time when the message was created.</param>
public sealed record ChatMessage(ChatRole Role, string Content, DateTime Timestamp);

/// <summary>
/// Defines supported chat message author roles.
/// </summary>
public enum ChatRole
{
    /// <summary>
    /// Message authored by the user.
    /// </summary>
    User,

    /// <summary>
    /// Message authored by the assistant.
    /// </summary>
    Assistant
}
