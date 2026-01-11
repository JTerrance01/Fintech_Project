using FreelancerFreedom.Application.Dashboard.DTOs;
using MediatR;

namespace FreelancerFreedom.Application.Dashboard.Queries;

public record GetDashboardDataQuery : IRequest<DashboardDataDto>;
