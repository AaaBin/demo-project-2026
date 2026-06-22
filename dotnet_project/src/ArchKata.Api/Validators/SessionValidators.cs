using ArchKata.Api.Models;
using FluentValidation;

namespace ArchKata.Api.Validators;

/// <summary>
/// Validator for creating a session.
/// </summary>
public class CreateSessionRequestValidator : AbstractValidator<CreateSessionRequest>
{
    public CreateSessionRequestValidator()
    {
        RuleFor(x => x.KataId)
            .NotEmpty().WithMessage("Kata ID is required");
    }
}

/// <summary>
/// Validator for updating design.
/// </summary>
public class UpdateDesignRequestValidator : AbstractValidator<UpdateDesignRequest>
{
    public UpdateDesignRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Design content is required")
            .MinimumLength(100).WithMessage("Design should be at least 100 characters for meaningful architecture description")
            .MaximumLength(50000).WithMessage("Design must not exceed 50000 characters");
    }
}

/// <summary>
/// Validator for chat messages.
/// </summary>
public class ChatMessageRequestValidator : AbstractValidator<ChatMessageRequest>
{
    public ChatMessageRequestValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Message is required")
            .MaximumLength(2000).WithMessage("Message must not exceed 2000 characters");
    }
}
