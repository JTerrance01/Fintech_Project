using FreelancerFreedom.Application.Dashboard.DTOs;
using FreelancerFreedom.Application.Dashboard.Queries;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.Dashboard;

public class GetDashboardDataQueryHandler : IRequestHandler<GetDashboardDataQuery, DashboardDataDto>
{
    private readonly ApplicationDbContext _context;

    public GetDashboardDataQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardDataDto> Handle(GetDashboardDataQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        // Get all invoices with their line items for calculations
        var invoices = await _context.Invoices
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .ToListAsync(cancellationToken);

        // Calculate metrics
        var paidInvoices = invoices.Where(i => i.Status == InvoiceStatus.Paid).ToList();
        var sentInvoices = invoices.Where(i => i.Status == InvoiceStatus.Sent).ToList();
        var overdueInvoices = sentInvoices.Where(i => i.DueDate.HasValue && i.DueDate.Value < now).ToList();
        var outstandingInvoices = sentInvoices.Where(i => !i.DueDate.HasValue || i.DueDate.Value >= now).ToList();
        var draftInvoices = invoices.Where(i => i.Status == InvoiceStatus.Draft).ToList();

        // Total paid amount
        var totalPaid = paidInvoices.Sum(i => i.Total);

        // Outstanding amount (sent but not overdue)
        var outstanding = outstandingInvoices.Sum(i => i.Total);

        // Overdue amount (sent and past due date)
        var overdue = overdueInvoices.Sum(i => i.Total);

        // Calculate MRR from recurring profiles
        var mrr = await _context.RecurringProfiles
            .Where(r => r.Status == RecurringProfileStatus.Active)
            .SumAsync(r => r.Amount * (
                r.Interval == RecurringInterval.Weekly ? 4.33m :
                r.Interval == RecurringInterval.Monthly ? 1m :
                r.Interval == RecurringInterval.Annually ? (1m / 12m) : 1m
            ), cancellationToken);

        // Get client count
        var totalClients = await _context.Clients.CountAsync(cancellationToken);

        // Calculate payment fees and net revenue
        // All payments in the database are successful (recorded by webhook on success)
        var paymentMetrics = await _context.Payments
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalFees = g.Sum(p => p.StripeFee),
                TotalGross = g.Sum(p => p.GrossAmount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var totalFees = paymentMetrics?.TotalFees ?? 0;
        var netRevenue = (paymentMetrics?.TotalGross ?? 0) - totalFees;

        // Get recent invoices (top 5)
        var recentInvoices = invoices
            .OrderByDescending(i => i.CreatedAt)
            .Take(5)
            .Select(i => new RecentInvoiceDto(
                i.Id,
                i.InvoiceNumber,
                i.Client.Name,
                GetDisplayStatus(i.Status, i.DueDate, now),
                i.Total,
                i.IssueDate,
                i.DueDate))
            .ToList();

        var metrics = new DashboardMetricsDto(
            TotalPaid: totalPaid,
            Outstanding: outstanding,
            Overdue: overdue,
            Mrr: mrr,
            TotalClients: totalClients,
            TotalInvoices: invoices.Count,
            DraftInvoices: draftInvoices.Count,
            SentInvoices: sentInvoices.Count,
            OverdueInvoices: overdueInvoices.Count,
            TotalFees: totalFees,
            NetRevenue: netRevenue);

        return new DashboardDataDto(metrics, recentInvoices);
    }

    private static string GetDisplayStatus(InvoiceStatus status, DateTime? dueDate, DateTime now)
    {
        if (status == InvoiceStatus.Sent && dueDate.HasValue && dueDate.Value < now)
        {
            return "Overdue";
        }
        return status.ToString();
    }
}
