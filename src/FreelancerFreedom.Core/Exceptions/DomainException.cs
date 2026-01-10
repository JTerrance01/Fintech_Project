namespace FreelancerFreedom.Core.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}

public class NotFoundException : DomainException
{
    public NotFoundException(string entityName, Guid id)
        : base($"{entityName} with id '{id}' was not found.") { }
}

public class UnauthorizedTenantAccessException : DomainException
{
    public UnauthorizedTenantAccessException()
        : base("You do not have access to this resource.") { }
}

public class InvoiceAlreadyPaidException : DomainException
{
    public InvoiceAlreadyPaidException(Guid invoiceId)
        : base($"Invoice '{invoiceId}' has already been paid.") { }
}

public class InvalidOperationDomainException : DomainException
{
    public InvalidOperationDomainException(string message) : base(message) { }
}
