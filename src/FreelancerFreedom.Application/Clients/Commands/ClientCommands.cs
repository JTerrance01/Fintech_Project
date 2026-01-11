using FreelancerFreedom.Application.Clients.DTOs;
using MediatR;

namespace FreelancerFreedom.Application.Clients.Commands;

public record GetClientsQuery : IRequest<ClientListResponse>;

public record GetClientByIdQuery(Guid Id) : IRequest<ClientDto?>;

public record CreateClientCommand(CreateClientRequest Request) : IRequest<ClientDto>;

public record UpdateClientCommand(Guid Id, UpdateClientRequest Request) : IRequest<ClientDto>;

public record DeleteClientCommand(Guid Id) : IRequest<bool>;
