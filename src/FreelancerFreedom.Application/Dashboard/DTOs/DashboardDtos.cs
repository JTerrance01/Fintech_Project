namespace FreelancerFreedom.Application.Dashboard.DTOs;

public record DashboardMetricsDto(
    decimal TotalPaid,
    decimal Outstanding,
    decimal Overdue,
    decimal Mrr,
    int TotalClients,
    int TotalInvoices,
    int DraftInvoices,
    int SentInvoices,
    int OverdueInvoices,
    decimal TotalFees,
    decimal NetRevenue);

public record RecentInvoiceDto(
    Guid Id,
    string InvoiceNumber,
    string ClientName,
    string Status,
    decimal Total,
    DateTime IssueDate,
    DateTime? DueDate);

public record DashboardDataDto(
    DashboardMetricsDto Metrics,
    List<RecentInvoiceDto> RecentInvoices);
