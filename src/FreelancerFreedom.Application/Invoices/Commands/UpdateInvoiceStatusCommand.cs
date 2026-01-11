using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Core.Enums;
using MediatR;

namespace FreelancerFreedom.Application.Invoices.Commands;

public record UpdateInvoiceStatusRequest(InvoiceStatus Status);

public record UpdateInvoiceStatusCommand(Guid Id, UpdateInvoiceStatusRequest Request) : IRequest<InvoiceDto>;
