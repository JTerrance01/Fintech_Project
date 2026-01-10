using FreelancerFreedom.Application.Auth.DTOs;
using MediatR;

namespace FreelancerFreedom.Application.Auth.Commands;

public record RefreshTokenCommand(RefreshTokenRequest Request) : IRequest<AuthResponse>;
