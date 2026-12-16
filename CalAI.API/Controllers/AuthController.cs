using CalAI.API.Contracts;
using CalAI.API.Services;
using CalAI.Core.DTOs;
using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CalAI.API.Controllers;

/// <summary>
/// Provides registration and login endpoints.
/// </summary>
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController(IUserRepository userRepository, JwtTokenService jwtTokenService) : ControllerBase
{
    /// <summary>
    /// Checks whether an email address is available for registration.
    /// </summary>
    [HttpGet("email-availability")]
    public async Task<ActionResult<EmailAvailabilityResponse>> CheckEmailAvailability(
        [FromQuery] string email,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new ErrorResponse("Email is required."));
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var existing = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        return Ok(new EmailAvailabilityResponse(existing is null));
    }

    /// <summary>
    /// Registers a new user account.
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existing = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (existing is not null)
        {
            return Conflict(new ErrorResponse("Email is already registered."));
        }

        var user = new User(
            Guid.NewGuid(),
            normalizedEmail,
            BCrypt.Net.BCrypt.HashPassword(request.Password),
            request.Name,
            request.BirthDate,
            request.Gender,
            request.HeightCm,
            request.WeightKg,
            request.ActivityLevel,
            request.GoalType,
            DateTime.UtcNow);

        await userRepository.CreateAsync(user, cancellationToken);

        return Ok(ToAuthResponse(user));
    }

    /// <summary>
    /// Authenticates an existing user account.
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new ErrorResponse("Invalid email or password."));
        }

        return Ok(ToAuthResponse(user));
    }

    private AuthResponse ToAuthResponse(User user) =>
        new(jwtTokenService.CreateToken(user), user.Id, user.Email, user.Name);
}
