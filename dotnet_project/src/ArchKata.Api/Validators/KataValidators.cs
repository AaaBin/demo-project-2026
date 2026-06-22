using ArchKata.Api.Models;
using FluentValidation;

namespace ArchKata.Api.Validators;

/// <summary>
/// Validator for creating a kata.
/// </summary>
public class CreateKataRequestValidator : AbstractValidator<CreateKataRequest>
{
    public CreateKataRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Kata name is required")
            .MaximumLength(200).WithMessage("Kata name must not exceed 200 characters")
            .Matches(@"^[a-zA-Z0-9\s\-_]+$").WithMessage("Kata name can only contain letters, numbers, spaces, hyphens, and underscores");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required")
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");

        RuleFor(x => x.Story)
            .NotEmpty().WithMessage("Story is required")
            .MaximumLength(5000).WithMessage("Story must not exceed 5000 characters");

        RuleFor(x => x.Requirement)
            .NotEmpty().WithMessage("Requirements are required")
            .MaximumLength(5000).WithMessage("Requirements must not exceed 5000 characters");

        RuleFor(x => x.Constraint)
            .NotEmpty().WithMessage("Constraints are required")
            .MaximumLength(5000).WithMessage("Constraints must not exceed 5000 characters");
    }
}

/// <summary>
/// Validator for updating a kata.
/// </summary>
public class UpdateKataRequestValidator : AbstractValidator<UpdateKataRequest>
{
    public UpdateKataRequestValidator()
    {
        When(x => x.Description != null, () =>
        {
            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description cannot be empty")
                .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");
        });

        When(x => x.Story != null, () =>
        {
            RuleFor(x => x.Story)
                .NotEmpty().WithMessage("Story cannot be empty")
                .MaximumLength(5000).WithMessage("Story must not exceed 5000 characters");
        });

        When(x => x.Requirement != null, () =>
        {
            RuleFor(x => x.Requirement)
                .NotEmpty().WithMessage("Requirements cannot be empty")
                .MaximumLength(5000).WithMessage("Requirements must not exceed 5000 characters");
        });

        When(x => x.Constraint != null, () =>
        {
            RuleFor(x => x.Constraint)
                .NotEmpty().WithMessage("Constraints cannot be empty")
                .MaximumLength(5000).WithMessage("Constraints must not exceed 5000 characters");
        });

        // At least one field must be provided
        RuleFor(x => x)
            .Must(x => x.Description != null || x.Story != null || x.Requirement != null || x.Constraint != null)
            .WithMessage("At least one field must be provided for update");
    }
}
