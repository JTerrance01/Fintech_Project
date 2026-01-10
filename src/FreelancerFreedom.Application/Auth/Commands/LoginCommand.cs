using FreelancerFreedom.Application.Auth.DTOs;
using MediatR;

namespace FreelancerFreedom.Application.Auth.Commands;

public record LoginCommand(LoginRequest Request) : IRequest<AuthResponse>;
