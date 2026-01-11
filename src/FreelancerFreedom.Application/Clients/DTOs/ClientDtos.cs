namespace FreelancerFreedom.Application.Clients.DTOs;

public record ClientDto(
    Guid Id,
    string Name,
    string Email,
    string? Phone,
    string? Address,
    string? Company,
    DateTime CreatedAt,
    int InvoiceCount,
    decimal TotalBilled);

public record CreateClientRequest(
    string Name,
    string Email,
    string? Phone,
    string? Address,
    string? Company);

public record UpdateClientRequest(
    string Name,
    string Email,
    string? Phone,
    string? Address,
    string? Company);

public record ClientListResponse(
    List<ClientDto> Clients,
    int TotalCount);
