using FreelancerFreedom.Core.Enums;

namespace FreelancerFreedom.Application.Invoices.DTOs;

public record InvoiceDto(
    Guid Id,
    Guid PublicGuid,
    string InvoiceNumber,
    InvoiceStatus Status,
    DateTime IssueDate,
    DateTime? DueDate,
    DateTime? PaidDate,
    string? Notes,
    decimal TaxRate,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    Guid ClientId,
    string ClientName,
    DateTime CreatedAt,
    List<InvoiceLineItemDto> LineItems);

public record InvoiceLineItemDto(
    Guid Id,
    string Description,
    decimal Quantity,
    decimal Rate,
    decimal Total);

public record InvoiceListResponse(
    List<InvoiceSummaryDto> Invoices,
    int TotalCount);

public record InvoiceSummaryDto(
    Guid Id,
    string InvoiceNumber,
    InvoiceStatus Status,
    DateTime IssueDate,
    DateTime? DueDate,
    decimal Total,
    Guid ClientId,
    string ClientName);

public record CreateInvoiceRequest(
    Guid ClientId,
    DateTime IssueDate,
    DateTime? DueDate,
    string? Notes,
    decimal TaxRate,
    List<CreateLineItemRequest> LineItems);

public record CreateLineItemRequest(
    string Description,
    decimal Quantity,
    decimal Rate);

public record UpdateInvoiceRequest(
    Guid ClientId,
    DateTime IssueDate,
    DateTime? DueDate,
    string? Notes,
    decimal TaxRate,
    List<UpdateLineItemRequest> LineItems);

public record UpdateLineItemRequest(
    Guid? Id,
    string Description,
    decimal Quantity,
    decimal Rate);
