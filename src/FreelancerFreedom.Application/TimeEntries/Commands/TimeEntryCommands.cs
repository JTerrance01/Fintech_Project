using MediatR;
using FreelancerFreedom.Application.TimeEntries.DTOs;
using FreelancerFreedom.Application.Invoices.DTOs;

namespace FreelancerFreedom.Application.TimeEntries.Commands;

// Queries
public record GetTimeEntriesQuery(bool? IsBilled = null, Guid? ClientId = null) : IRequest<TimeEntryListResponse>;
public record GetTimeEntryByIdQuery(Guid Id) : IRequest<TimeEntryDto?>;
public record GetActiveTimerQuery : IRequest<TimeEntryDto?>;

// Commands
public record CreateTimeEntryCommand(CreateTimeEntryRequest Request) : IRequest<TimeEntryDto>;
public record UpdateTimeEntryCommand(Guid Id, UpdateTimeEntryRequest Request) : IRequest<TimeEntryDto>;
public record DeleteTimeEntryCommand(Guid Id) : IRequest<bool>;

// Timer-specific commands
public record StartTimerCommand(StartTimerRequest Request) : IRequest<StartTimerResponse>;
public record StopTimerCommand(Guid Id, StopTimerRequest Request) : IRequest<TimeEntryDto>;

// Convert to invoice
public record ConvertTimeEntriesToInvoiceCommand(ConvertToInvoiceRequest Request) : IRequest<InvoiceDto>;
