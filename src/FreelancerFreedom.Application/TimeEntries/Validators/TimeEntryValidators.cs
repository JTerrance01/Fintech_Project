using FluentValidation;
using FreelancerFreedom.Application.TimeEntries.DTOs;

namespace FreelancerFreedom.Application.TimeEntries.Validators;

public class CreateTimeEntryRequestValidator : AbstractValidator<CreateTimeEntryRequest>
{
    public CreateTimeEntryRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client is required");

        RuleFor(x => x.StartTime)
            .NotEmpty().WithMessage("Start time is required")
            .LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(5)).WithMessage("Start time cannot be in the future");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime).WithMessage("End time must be after start time")
            .When(x => x.EndTime.HasValue);

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.HourlyRate)
            .GreaterThanOrEqualTo(0).WithMessage("Hourly rate must be non-negative")
            .LessThanOrEqualTo(10000).WithMessage("Hourly rate must not exceed 10,000");
    }
}

public class UpdateTimeEntryRequestValidator : AbstractValidator<UpdateTimeEntryRequest>
{
    public UpdateTimeEntryRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client is required");

        RuleFor(x => x.StartTime)
            .NotEmpty().WithMessage("Start time is required")
            .LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(5)).WithMessage("Start time cannot be in the future");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime).WithMessage("End time must be after start time")
            .LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(5)).WithMessage("End time cannot be in the future")
            .When(x => x.EndTime.HasValue);

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.HourlyRate)
            .GreaterThanOrEqualTo(0).WithMessage("Hourly rate must be non-negative")
            .LessThanOrEqualTo(10000).WithMessage("Hourly rate must not exceed 10,000");
    }
}

public class StartTimerRequestValidator : AbstractValidator<StartTimerRequest>
{
    public StartTimerRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client is required");

        RuleFor(x => x.HourlyRate)
            .GreaterThanOrEqualTo(0).WithMessage("Hourly rate must be non-negative")
            .LessThanOrEqualTo(10000).WithMessage("Hourly rate must not exceed 10,000");
    }
}

public class StopTimerRequestValidator : AbstractValidator<StopTimerRequest>
{
    public StopTimerRequestValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required when stopping timer")
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");
    }
}

public class ConvertToInvoiceRequestValidator : AbstractValidator<ConvertToInvoiceRequest>
{
    public ConvertToInvoiceRequestValidator()
    {
        RuleFor(x => x.TimeEntryIds)
            .NotEmpty().WithMessage("At least one time entry is required")
            .Must(x => x.Distinct().Count() == x.Count).WithMessage("Duplicate time entries are not allowed");

        RuleFor(x => x.IssueDate)
            .NotEmpty().WithMessage("Issue date is required");

        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(x => x.IssueDate).WithMessage("Due date must be on or after issue date")
            .When(x => x.DueDate.HasValue);

        RuleFor(x => x.TaxRate)
            .GreaterThanOrEqualTo(0).WithMessage("Tax rate must be non-negative")
            .LessThanOrEqualTo(100).WithMessage("Tax rate must not exceed 100%");
    }
}
