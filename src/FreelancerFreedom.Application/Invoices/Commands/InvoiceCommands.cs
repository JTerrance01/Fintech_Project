using FreelancerFreedom.Application.Invoices.DTOs;
using MediatR;

namespace FreelancerFreedom.Application.Invoices.Commands;

public record GetInvoicesQuery : IRequest<InvoiceListResponse>;

public record GetInvoiceByIdQuery(Guid Id) : IRequest<InvoiceDto?>;

public record CreateInvoiceCommand(CreateInvoiceRequest Request) : IRequest<InvoiceDto>;

public record UpdateInvoiceCommand(Guid Id, UpdateInvoiceRequest Request) : IRequest<InvoiceDto>;

public record DeleteInvoiceCommand(Guid Id) : IRequest<bool>;

public record SendInvoiceCommand(Guid Id) : IRequest<InvoiceDto>;
