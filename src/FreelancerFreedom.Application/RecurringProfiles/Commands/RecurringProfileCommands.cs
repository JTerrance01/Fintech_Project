using MediatR;
using FreelancerFreedom.Application.RecurringProfiles.DTOs;

namespace FreelancerFreedom.Application.RecurringProfiles.Commands;

// Queries
public record GetRecurringProfilesQuery(bool? ActiveOnly = null) : IRequest<RecurringProfileListResponse>;
public record GetRecurringProfileByIdQuery(Guid Id) : IRequest<RecurringProfileDto?>;

// Commands
public record CreateRecurringProfileCommand(CreateRecurringProfileRequest Request) : IRequest<RecurringProfileDto>;
public record UpdateRecurringProfileCommand(Guid Id, UpdateRecurringProfileRequest Request) : IRequest<RecurringProfileDto>;
public record UpdateRecurringProfileStatusCommand(Guid Id, UpdateRecurringProfileStatusRequest Request) : IRequest<RecurringProfileDto>;
public record DeleteRecurringProfileCommand(Guid Id) : IRequest<bool>;
