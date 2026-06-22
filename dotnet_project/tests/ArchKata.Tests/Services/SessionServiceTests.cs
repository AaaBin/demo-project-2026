using ArchKata.Core.Entities;
using ArchKata.Core.Enums;
using ArchKata.Core.Interfaces;
using ArchKata.Core.StateMachine;
using ArchKata.Infrastructure.Data;
using ArchKata.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ArchKata.Tests.Services;

/// <summary>
/// Unit tests for SessionService.
/// </summary>
public class SessionServiceTests : IDisposable
{
    private readonly ArchKataDbContext _context;
    private readonly Mock<ILogger<SessionService>> _loggerMock;
    private readonly SessionService _service;

    public SessionServiceTests()
    {
        var options = new DbContextOptionsBuilder<ArchKataDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ArchKataDbContext(options);
        _loggerMock = new Mock<ILogger<SessionService>>();
        _service = new SessionService(_context, _loggerMock.Object);

        // Initialize Hangfire JobStorage with a mock for unit testing static BackgroundJob calls
        var mockConnection = new Mock<Hangfire.Storage.IStorageConnection>();
        var mockStorage = new Mock<Hangfire.JobStorage>();
        mockStorage.Setup(x => x.GetConnection()).Returns(mockConnection.Object);
        Hangfire.JobStorage.Current = mockStorage.Object;
    }

    [Fact]
    public async Task CreateSessionAsync_ShouldCreateSessionInDesignPhase()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var kata = new Kata
        {
            Id = Guid.NewGuid(),
            Name = "Test Kata",
            Description = "Test Description",
            Story = "Test Story",
            Requirement = "Test Requirement",
            Constraint = "Test Constraint"
        };
        _context.Katas.Add(kata);
        await _context.SaveChangesAsync();

        // Act
        var session = await _service.CreateSessionAsync(userId, kata.Id);

        // Assert
        session.Should().NotBeNull();
        session.UserId.Should().Be(userId);
        session.Phase.Should().Be(SessionPhase.Design);
        session.Kata.Should().NotBeNull();
        session.Design.Should().BeEmpty();
        session.Reviews.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateSessionAsync_WhenKataNotFound_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var nonExistentKataId = Guid.NewGuid();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateSessionAsync(userId, nonExistentKataId));
    }

    [Fact]
    public async Task UpdateDesignAsync_ShouldCreateVersionedDesign()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var session = await CreateTestSession(userId);
        var designContent1 = "First design version with detailed architecture description and components for testing purposes";
        var designContent2 = "Second design version with improved architecture and additional components for comprehensive testing";

        // Act
        var design1 = await _service.UpdateDesignAsync(session.Id, userId, designContent1);
        var design2 = await _service.UpdateDesignAsync(session.Id, userId, designContent2);

        // Assert
        design1.Should().NotBeNull();
        design1!.Seq.Should().Be(1);
        design1.Content.Should().Be(designContent1);

        design2.Should().NotBeNull();
        design2!.Seq.Should().Be(2);
        design2.Content.Should().Be(designContent2);

        // Verify session has both versions
        var updatedSession = await _context.Sessions.FindAsync(session.Id);
        updatedSession!.Design.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateDesignAsync_WhenNotInDesignOrRevisionPhase_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var session = await CreateTestSession(userId);
        session.Phase = SessionPhase.Discussion; // Not a design phase
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateDesignAsync(session.Id, userId, "Some design content for testing purposes"));
    }

    [Fact]
    public async Task TriggerPhaseTransitionAsync_ShouldCreateJobAndReturnJobId()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var session = await CreateTestSession(userId);
        
        // Add a design so we can transition
        session.Design.Add(new SessionDesign 
        { 
            Seq = 1, 
            Content = "Initial design with comprehensive architecture description and detailed components for testing" 
        });
        await _context.SaveChangesAsync();

        // Act
        var jobId = await _service.TriggerPhaseTransitionAsync(session.Id, userId);

        // Assert
        jobId.Should().NotBeNull();
        
        var job = await _context.PhaseTransitionJobs.FindAsync(jobId!.Value);
        job.Should().NotBeNull();
        job!.SessionId.Should().Be(session.Id);
        job.FromPhase.Should().Be(SessionPhase.Design);
        job.ToPhase.Should().Be(SessionPhase.Review);
        job.Status.Should().Be(JobStatus.Pending);
    }

    [Fact]
    public async Task TriggerPhaseTransitionAsync_WhenNoDesignSubmitted_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var session = await CreateTestSession(userId);
        // No design added

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.TriggerPhaseTransitionAsync(session.Id, userId));
    }

    [Fact]
    public async Task AddUserMessageAsync_ShouldAddMessageToReview()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var session = await CreateTestSession(userId);
        session.Phase = SessionPhase.Discussion;
        session.Reviews.Add(new SessionReview
        {
            Seq = 1,
            Reviewer = new ReviewerSnapshot
            {
                ReviewerId = Guid.NewGuid(),
                Name = "Test Reviewer",
                SystemPrompt = "Test prompt"
            },
            Review = "Test review",
            Discuss = new List<DiscussMessage>(),
            Rating = 0
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.AddUserMessageAsync(session.Id, userId, 1, "Test message");

        // Assert
        result.Should().BeTrue();
        
        var updatedSession = await _context.Sessions
            .Include(s => s.Reviews)
            .FirstAsync(s => s.Id == session.Id);
        updatedSession.Reviews[0].Discuss.Should().HaveCount(1);
        updatedSession.Reviews[0].Discuss[0].Role.Should().Be(MessageRole.User);
        updatedSession.Reviews[0].Discuss[0].Message.Should().Be("Test message");
    }

    [Fact]
    public async Task GetSessionsAsync_ShouldReturnPaginatedResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        await CreateTestSession(userId);
        await CreateTestSession(userId);
        await CreateTestSession(userId);

        // Act
        var (sessions, total) = await _service.GetSessionsAsync(userId, page: 1, pageSize: 2);

        // Assert
        sessions.Should().HaveCount(2);
        total.Should().Be(3);
    }

    private async Task<Session> CreateTestSession(Guid userId)
    {
        var kata = new Kata
        {
            Id = Guid.NewGuid(),
            Name = $"Test Kata {Guid.NewGuid()}",
            Description = "Test Description",
            Story = "Test Story",
            Requirement = "Test Requirement",
            Constraint = "Test Constraint"
        };
        _context.Katas.Add(kata);
        await _context.SaveChangesAsync();

        var session = new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Phase = SessionPhase.Design,
            Kata = kata,
            Design = new List<SessionDesign>(),
            Reviews = new List<SessionReview>(),
            CreatedAt = DateTime.UtcNow
        };
        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        return session;
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
