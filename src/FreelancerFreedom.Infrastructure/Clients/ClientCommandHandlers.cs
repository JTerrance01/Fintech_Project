using FreelancerFreedom.Application.Clients.Commands;
using FreelancerFreedom.Application.Clients.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.Clients;

public class GetClientsQueryHandler : IRequestHandler<GetClientsQuery, ClientListResponse>
{
    private readonly ApplicationDbContext _context;

    public GetClientsQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClientListResponse> Handle(GetClientsQuery request, CancellationToken cancellationToken)
    {
        var clients = await _context.Clients
            .Include(c => c.Invoices)
                .ThenInclude(i => i.LineItems)
            .OrderBy(c => c.Name)
            .Select(c => new ClientDto(
                c.Id,
                c.Name,
                c.Email,
                c.Phone,
                c.Address,
                c.Company,
                c.CreatedAt,
                c.Invoices.Count,
                c.Invoices.Sum(i => i.LineItems.Sum(li => li.Quantity * li.Rate) * (1 + i.TaxRate))))
            .ToListAsync(cancellationToken);

        return new ClientListResponse(clients, clients.Count);
    }
}

public class GetClientByIdQueryHandler : IRequestHandler<GetClientByIdQuery, ClientDto?>
{
    private readonly ApplicationDbContext _context;

    public GetClientByIdQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClientDto?> Handle(GetClientByIdQuery request, CancellationToken cancellationToken)
    {
        var client = await _context.Clients
            .Include(c => c.Invoices)
                .ThenInclude(i => i.LineItems)
            .Where(c => c.Id == request.Id)
            .Select(c => new ClientDto(
                c.Id,
                c.Name,
                c.Email,
                c.Phone,
                c.Address,
                c.Company,
                c.CreatedAt,
                c.Invoices.Count,
                c.Invoices.Sum(i => i.LineItems.Sum(li => li.Quantity * li.Rate) * (1 + i.TaxRate))))
            .FirstOrDefaultAsync(cancellationToken);

        return client;
    }
}

public class CreateClientCommandHandler : IRequestHandler<CreateClientCommand, ClientDto>
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CreateClientCommandHandler(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<ClientDto> Handle(CreateClientCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context not established");

        var request = command.Request;

        var client = new Client
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            Address = request.Address,
            Company = request.Company
        };

        _context.Clients.Add(client);
        await _context.SaveChangesAsync(cancellationToken);

        return new ClientDto(
            client.Id,
            client.Name,
            client.Email,
            client.Phone,
            client.Address,
            client.Company,
            client.CreatedAt,
            0,
            0);
    }
}

public class UpdateClientCommandHandler : IRequestHandler<UpdateClientCommand, ClientDto>
{
    private readonly ApplicationDbContext _context;

    public UpdateClientCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClientDto> Handle(UpdateClientCommand command, CancellationToken cancellationToken)
    {
        var client = await _context.Clients
            .Include(c => c.Invoices)
                .ThenInclude(i => i.LineItems)
            .FirstOrDefaultAsync(c => c.Id == command.Id, cancellationToken);

        if (client == null)
        {
            throw new NotFoundException("Client", command.Id);
        }

        var request = command.Request;
        client.Name = request.Name;
        client.Email = request.Email;
        client.Phone = request.Phone;
        client.Address = request.Address;
        client.Company = request.Company;

        await _context.SaveChangesAsync(cancellationToken);

        return new ClientDto(
            client.Id,
            client.Name,
            client.Email,
            client.Phone,
            client.Address,
            client.Company,
            client.CreatedAt,
            client.Invoices.Count,
            client.Invoices.Sum(i => i.Total));
    }
}

public class DeleteClientCommandHandler : IRequestHandler<DeleteClientCommand, bool>
{
    private readonly ApplicationDbContext _context;

    public DeleteClientCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteClientCommand command, CancellationToken cancellationToken)
    {
        var client = await _context.Clients
            .Include(c => c.Invoices)
            .FirstOrDefaultAsync(c => c.Id == command.Id, cancellationToken);

        if (client == null)
        {
            throw new NotFoundException("Client", command.Id);
        }

        if (client.Invoices.Any())
        {
            throw new DomainException("Cannot delete client with existing invoices. Delete the invoices first.");
        }

        _context.Clients.Remove(client);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
