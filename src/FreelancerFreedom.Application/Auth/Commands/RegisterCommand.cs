using FreelancerFreedom.Application.Auth.DTOs;
using MediatR;

namespace FreelancerFreedom.Application.Auth.Commands;

public record RegisterCommand(RegisterRequest Request) : IRequest<AuthResponse>;
