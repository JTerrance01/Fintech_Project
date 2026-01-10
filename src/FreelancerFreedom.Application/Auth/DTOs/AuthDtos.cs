namespace FreelancerFreedom.Application.Auth.DTOs;

public record RegisterRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? BusinessName = null);

public record LoginRequest(
    string Email,
    string Password);

public record AuthResponse(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string Token,
    string RefreshToken,
    DateTime ExpiresAt);

public record RefreshTokenRequest(string RefreshToken);
