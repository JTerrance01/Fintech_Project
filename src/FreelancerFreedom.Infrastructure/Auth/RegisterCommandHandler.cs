using FreelancerFreedom.Application.Auth.Commands;
using FreelancerFreedom.Application.Auth.DTOs;
using FreelancerFreedom.Application.Common.Interfaces;
using FreelancerFreedom.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace FreelancerFreedom.Infrastructure.Auth;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, AuthResponse>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public RegisterCommandHandler(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    public async Task<AuthResponse> Handle(RegisterCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            // Use generic message to prevent user enumeration
            throw new InvalidOperationException("Unable to create account. Please check your information and try again.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            BusinessName = request.BusinessName,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to create user: {errors}");
        }

        var token = _jwtService.GenerateToken(user.Id, user.Email!, user.FirstName);
        var refreshToken = await _jwtService.CreateRefreshTokenAsync(user.Id);

        return new AuthResponse(
            UserId: user.Id,
            Email: user.Email!,
            FirstName: user.FirstName,
            LastName: user.LastName,
            Token: token,
            RefreshToken: refreshToken.Token,
            ExpiresAt: DateTime.UtcNow.AddMinutes(15));
    }
}
