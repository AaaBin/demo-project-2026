using ArchKata.Api.Models;
using FluentValidation;

namespace ArchKata.Api.Validators;

/// <summary>
/// Validator for creating a reviewer.
/// </summary>
public class CreateReviewerRequestValidator : AbstractValidator<CreateReviewerRequest>
{
    public CreateReviewerRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Reviewer name is required")
            .MaximumLength(200).WithMessage("Reviewer name must not exceed 200 characters");

        RuleFor(x => x.SystemPrompt)
            .NotEmpty().WithMessage("System prompt is required")
            .MinimumLength(50).WithMessage("System prompt should be at least 50 characters for meaningful context")
            .MaximumLength(10000).WithMessage("System prompt must not exceed 10000 characters");
    }
}

/// <summary>
/// Validator for updating a reviewer.
/// </summary>
public class UpdateReviewerRequestValidator : AbstractValidator<UpdateReviewerRequest>
{
    public UpdateReviewerRequestValidator()
    {
        When(x => x.Name != null, () =>
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Reviewer name cannot be empty")
                .MaximumLength(200).WithMessage("Reviewer name must not exceed 200 characters");
        });

        When(x => x.SystemPrompt != null, () =>
        {
            RuleFor(x => x.SystemPrompt)
                .NotEmpty().WithMessage("System prompt cannot be empty")
                .MinimumLength(50).WithMessage("System prompt should be at least 50 characters")
                .MaximumLength(10000).WithMessage("System prompt must not exceed 10000 characters");
        });

        // At least one field must be provided
        RuleFor(x => x)
            .Must(x => x.Name != null || x.SystemPrompt != null)
            .WithMessage("At least one field must be provided for update");
    }
}
