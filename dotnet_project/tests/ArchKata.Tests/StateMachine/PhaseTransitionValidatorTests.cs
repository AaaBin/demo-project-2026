using ArchKata.Core.Enums;
using ArchKata.Core.StateMachine;
using FluentAssertions;
using Xunit;

namespace ArchKata.Tests.StateMachine;

/// <summary>
/// Unit tests for PhaseTransitionValidator.
/// </summary>
public class PhaseTransitionValidatorTests
{
    [Theory]
    [InlineData(SessionPhase.Design, true)]
    [InlineData(SessionPhase.Discussion, true)]
    [InlineData(SessionPhase.Revision, true)]
    [InlineData(SessionPhase.Review, false)]
    [InlineData(SessionPhase.Rating, false)]
    [InlineData(SessionPhase.Complete, false)]
    public void CanUserTriggerTransition_ShouldReturnExpectedResult(
        SessionPhase currentPhase, bool expected)
    {
        // Act
        var result = PhaseTransitionValidator.CanUserTriggerTransition(currentPhase);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData(SessionPhase.Design, SessionPhase.Review)]
    [InlineData(SessionPhase.Discussion, SessionPhase.Revision)]
    [InlineData(SessionPhase.Revision, SessionPhase.Rating)]
    public void GetNextPhase_ShouldReturnCorrectNextPhase(
        SessionPhase currentPhase, SessionPhase expectedNext)
    {
        // Act
        var result = PhaseTransitionValidator.GetNextPhase(currentPhase);

        // Assert
        result.Should().Be(expectedNext);
    }

    [Fact]
    public void GetNextPhase_WhenInCompletePhase_ShouldThrow()
    {
        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => PhaseTransitionValidator.GetNextPhase(SessionPhase.Complete));
    }

    [Theory]
    [InlineData(SessionPhase.Review, SessionPhase.Discussion)]
    [InlineData(SessionPhase.Rating, SessionPhase.Complete)]
    public void GetAutoAdvancePhase_ShouldReturnExpectedPhase(
        SessionPhase interimPhase, SessionPhase expectedPhase)
    {
        // Act
        var result = PhaseTransitionValidator.GetAutoAdvancePhase(interimPhase);

        // Assert
        result.Should().Be(expectedPhase);
    }

    [Theory]
    [InlineData(SessionPhase.Design)]
    [InlineData(SessionPhase.Discussion)]
    [InlineData(SessionPhase.Revision)]
    [InlineData(SessionPhase.Complete)]
    public void GetAutoAdvancePhase_WhenNotInterimPhase_ShouldThrow(SessionPhase phase)
    {
        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => PhaseTransitionValidator.GetAutoAdvancePhase(phase));
    }

    [Theory]
    [InlineData(SessionPhase.Design, true)]
    [InlineData(SessionPhase.Revision, true)]
    [InlineData(SessionPhase.Review, false)]
    [InlineData(SessionPhase.Discussion, false)]
    [InlineData(SessionPhase.Rating, false)]
    [InlineData(SessionPhase.Complete, false)]
    public void CanUpdateDesign_ShouldReturnExpectedResult(SessionPhase phase, bool expected)
    {
        // Act
        var result = PhaseTransitionValidator.CanUpdateDesign(phase);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void CanDiscuss_ShouldReturnTrueOnlyForDiscussionPhase()
    {
        // Arrange & Act & Assert
        PhaseTransitionValidator.CanDiscuss(SessionPhase.Discussion).Should().BeTrue();
        PhaseTransitionValidator.CanDiscuss(SessionPhase.Design).Should().BeFalse();
        PhaseTransitionValidator.CanDiscuss(SessionPhase.Review).Should().BeFalse();
        PhaseTransitionValidator.CanDiscuss(SessionPhase.Revision).Should().BeFalse();
        PhaseTransitionValidator.CanDiscuss(SessionPhase.Rating).Should().BeFalse();
        PhaseTransitionValidator.CanDiscuss(SessionPhase.Complete).Should().BeFalse();
    }

    [Theory]
    [InlineData(SessionPhase.Review, true)]
    [InlineData(SessionPhase.Rating, true)]
    [InlineData(SessionPhase.Design, false)]
    [InlineData(SessionPhase.Discussion, false)]
    [InlineData(SessionPhase.Revision, false)]
    [InlineData(SessionPhase.Complete, false)]
    public void IsInterimPhase_ShouldReturnExpectedResult(SessionPhase phase, bool expected)
    {
        // Act
        var result = PhaseTransitionValidator.IsInterimPhase(phase);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void PhaseWorkflow_ShouldFollowExpectedSequence()
    {
        // Arrange
        var expectedSequence = new[]
        {
            SessionPhase.Design,
            SessionPhase.Review,
            SessionPhase.Discussion,
            SessionPhase.Revision,
            SessionPhase.Rating,
            SessionPhase.Complete
        };

        var currentPhase = SessionPhase.Design;
        var visitedPhases = new List<SessionPhase> { currentPhase };

        // Act - simulate user transitions
        // Design → Review (user triggers)
        currentPhase = PhaseTransitionValidator.GetNextPhase(currentPhase);
        visitedPhases.Add(currentPhase);
        
        // Review → Discussion (auto-advance)
        currentPhase = PhaseTransitionValidator.GetAutoAdvancePhase(currentPhase);
        visitedPhases.Add(currentPhase);
        
        // Discussion → Revision (user triggers)
        currentPhase = PhaseTransitionValidator.GetNextPhase(currentPhase);
        visitedPhases.Add(currentPhase);
        
        // Revision → Rating (user triggers)
        currentPhase = PhaseTransitionValidator.GetNextPhase(currentPhase);
        visitedPhases.Add(currentPhase);
        
        // Rating → Complete (auto-advance)
        currentPhase = PhaseTransitionValidator.GetAutoAdvancePhase(currentPhase);
        visitedPhases.Add(currentPhase);

        // Assert
        visitedPhases.Should().ContainInOrder(expectedSequence);
        visitedPhases.Should().HaveCount(expectedSequence.Length);
    }
}
