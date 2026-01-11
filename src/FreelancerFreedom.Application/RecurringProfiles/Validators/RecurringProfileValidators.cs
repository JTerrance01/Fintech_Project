using FluentValidation;
using FreelancerFreedom.Application.RecurringProfiles.DTOs;
using FreelancerFreedom.Core.Enums;

namespace FreelancerFreedom.Application.RecurringProfiles.Validators;

public class CreateRecurringProfileRequestValidator : AbstractValidator<CreateRecurringProfileRequest>
{
    public CreateRecurringProfileRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero")
            .LessThanOrEqualTo(1000000).WithMessage("Amount must not exceed 1,000,000");

        RuleFor(x => x.Interval)
            .IsInEnum().WithMessage("Invalid interval");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate).WithMessage("End date must be after start date")
            .When(x => x.EndDate.HasValue);

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client is required");
    }
}

public class UpdateRecurringProfileRequestValidator : AbstractValidator<UpdateRecurringProfileRequest>
{
    public UpdateRecurringProfileRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(200).WithMessage("Name must not exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero")
            .LessThanOrEqualTo(1000000).WithMessage("Amount must not exceed 1,000,000");

        RuleFor(x => x.Interval)
            .IsInEnum().WithMessage("Invalid interval");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate).WithMessage("End date must be after start date")
            .When(x => x.EndDate.HasValue);

        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("Client is required");
    }
}

public class UpdateRecurringProfileStatusRequestValidator : AbstractValidator<UpdateRecurringProfileStatusRequest>
{
    public UpdateRecurringProfileStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Invalid status");
    }
}
