namespace CalAI.API.Contracts;

/// <summary>
/// Represents an API error response.
/// </summary>
/// <param name="Message">The error message.</param>
public sealed record ErrorResponse(string Message);
