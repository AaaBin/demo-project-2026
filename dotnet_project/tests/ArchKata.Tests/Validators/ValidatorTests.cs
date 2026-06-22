using ArchKata.Api.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;
using Xunit;

namespace ArchKata.Tests.Validators;

/// <summary>
/// Unit tests for request validators.
/// </summary>
public class ValidatorTests
{
    [Fact]
    public void CreateKataRequest_WhenValid_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var validator = new CreateKataRequestValidator();
        var request = new Api.Models.CreateKataRequest(
            Name: "Microservice Chat App",
            Description: "Design a scalable chat system",
            Story: "Your startup needs a real-time chat application that supports millions of users with message history and presence indicators.",
            Requirement: "Support 10K concurrent users, <100ms message latency, message persistence, typing indicators",
            Constraint: "Budget $50K/month, 6-month timeline, 3-person team"
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateKataRequest_WhenNameIsEmpty_ShouldHaveValidationError()
    {
        // Arrange
        var validator = new CreateKataRequestValidator();
        var request = new Api.Models.CreateKataRequest(
            Name: "",
            Description: "Description",
            Story: "Story",
            Requirement: "Requirement",
            Constraint: "Constraint"
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void CreateKataRequest_WhenNameContainsInvalidCharacters_ShouldHaveValidationError()
    {
        // Arrange
        var validator = new CreateKataRequestValidator();
        var request = new Api.Models.CreateKataRequest(
            Name: "Invalid@Name#",
            Description: "Description",
            Story: "Story",
            Requirement: "Requirement",
            Constraint: "Constraint"
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void UpdateDesignRequest_WhenContentIsTooShort_ShouldHaveValidationError()
    {
        // Arrange
        var validator = new UpdateDesignRequestValidator();
        var request = new Api.Models.UpdateDesignRequest(Content: "Too short");

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Content);
    }

    [Fact]
    public void UpdateDesignRequest_WhenContentIsValid_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var validator = new UpdateDesignRequestValidator();
        var request = new Api.Models.UpdateDesignRequest(
            Content: "This is a comprehensive architecture design that includes multiple components, " +
                    "services, databases, and messaging systems to handle the requirements effectively."
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateReviewerRequest_WhenSystemPromptIsTooShort_ShouldHaveValidationError()
    {
        // Arrange
        var validator = new CreateReviewerRequestValidator();
        var request = new Api.Models.CreateReviewerRequest(
            Name: "Security Expert",
            SystemPrompt: "Short"
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SystemPrompt);
    }

    [Fact]
    public void CreateReviewerRequest_WhenValid_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var validator = new CreateReviewerRequestValidator();
        var request = new Api.Models.CreateReviewerRequest(
            Name: "Security Expert",
            SystemPrompt: "You are a security-focused software architect with 15 years of experience in building secure systems."
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ChatMessageRequest_WhenMessageIsTooLong_ShouldHaveValidationError()
    {
        // Arrange
        var validator = new ChatMessageRequestValidator();
        var request = new Api.Models.ChatMessageRequest(
            Message: new string('a', 2001) // Exceeds 2000 char limit
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Message);
    }

    [Fact]
    public void UpdateKataRequest_WhenNoFieldsProvided_ShouldHaveValidationError()
    {
        // Arrange
        var validator = new UpdateKataRequestValidator();
        var request = new Api.Models.UpdateKataRequest(
            Description: null,
            Story: null,
            Requirement: null,
            Constraint: null
        );

        // Act
        var result = validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x);
    }
}
