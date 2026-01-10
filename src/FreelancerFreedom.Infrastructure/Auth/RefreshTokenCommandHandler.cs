using FreelancerFreedom.Application.Auth.Commands;
using FreelancerFreedom.Application.Auth.DTOs;
using FreelancerFreedom.Application.Common.Interfaces;
using FreelancerFreedom.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace FreelancerFreedom.Infrastructure.Auth;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public RefreshTokenCommandHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    public async Task<AuthResponse> Handle(RefreshTokenCommand command, CancellationToken cancellationToken)
    {
        var existingToken = await _jwtService.GetRefreshTokenAsync(command.Request.RefreshToken);

        if (existingToken == null)
        {
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        if (!existingToken.IsActive)
        {
            // If someone tries to use a revoked/expired token, revoke all tokens for security
            if (existingToken.IsRevoked)
            {
                await _jwtService.RevokeAllUserTokensAsync(existingToken.UserId);
            }
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        var user = await _userManager.FindByIdAsync(existingToken.UserId.ToString());
        if (user == null)
        {
            throw new UnauthorizedAccessException("User not found.");
        }

        // Create new tokens (rotate refresh token)
        var newAccessToken = _jwtService.GenerateToken(user.Id, user.Email!, user.FirstName);
        var newRefreshToken = await _jwtService.CreateRefreshTokenAsync(user.Id);

        // Revoke old refresh token
        await _jwtService.RevokeRefreshTokenAsync(existingToken, newRefreshToken.Token);

        return new AuthResponse(
            UserId: user.Id,
            Email: user.Email!,
            FirstName: user.FirstName,
            LastName: user.LastName,
            Token: newAccessToken,
            RefreshToken: newRefreshToken.Token,
            ExpiresAt: DateTime.UtcNow.AddMinutes(15));
    }
}
