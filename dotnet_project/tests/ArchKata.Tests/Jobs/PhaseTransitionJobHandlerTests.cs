using ArchKata.Core.Entities;
using ArchKata.Core.Enums;
using ArchKata.Core.Interfaces;
using ArchKata.Infrastructure.Data;
using ArchKata.Infrastructure.Jobs;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ArchKata.Tests.Jobs;

/// <summary>
/// Unit tests for PhaseTransitionJobHandler.
/// </summary>
public class PhaseTransitionJobHandlerTests : IDisposable
{
    private readonly ArchKataDbContext _context;
    private readonly Mock<ILlmService> _llmServiceMock;
    private readonly Mock<ILogger<PhaseTransitionJobHandler>> _loggerMock;
    private readonly PhaseTransitionJobHandler _handler;

    public PhaseTransitionJobHandlerTests()
    {
        var options = new DbContextOptionsBuilder<ArchKataDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ArchKataDbContext(options);
        _llmServiceMock = new Mock<ILlmService>();
        _loggerMock = new Mock<ILogger<PhaseTransitionJobHandler>>();
        _handler = new PhaseTransitionJobHandler(_context, _llmServiceMock.Object, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task ExecuteAsync_WithRevisionTransition_ShouldAdvanceToRevisionPhaseAndCompleteJob()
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

        var session = new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kata = kata,
            Phase = SessionPhase.Discussion,
            CreatedAt = DateTime.UtcNow
        };
        _context.Sessions.Add(session);

        var job = new PhaseTransitionJob
        {
            JobId = Guid.NewGuid(),
            SessionId = session.Id,
            Status = JobStatus.Pending,
            FromPhase = SessionPhase.Discussion,
            ToPhase = SessionPhase.Revision,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.PhaseTransitionJobs.Add(job);
        await _context.SaveChangesAsync();

        // Act
        await _handler.ExecuteAsync(job.JobId);

        // Assert
        var updatedSession = await _context.Sessions.FindAsync(session.Id);
        updatedSession.Should().NotBeNull();
        updatedSession!.Phase.Should().Be(SessionPhase.Revision);

        var updatedJob = await _context.PhaseTransitionJobs.FindAsync(job.JobId);
        updatedJob.Should().NotBeNull();
        updatedJob!.Status.Should().Be(JobStatus.Completed);
        updatedJob.CompletedAt.Should().NotBeNull();
        updatedJob.Error.Should().BeNull();
    }

    [Fact]
    public async Task ExecuteAsync_WithRevisionTransition_WhenSessionNotInDiscussionPhase_ShouldFailJob()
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

        var session = new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kata = kata,
            Phase = SessionPhase.Design, // Invalid starting phase for Revision transition
            CreatedAt = DateTime.UtcNow
        };
        _context.Sessions.Add(session);

        var job = new PhaseTransitionJob
        {
            JobId = Guid.NewGuid(),
            SessionId = session.Id,
            Status = JobStatus.Pending,
            FromPhase = SessionPhase.Discussion,
            ToPhase = SessionPhase.Revision,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.PhaseTransitionJobs.Add(job);
        await _context.SaveChangesAsync();

        // Act
        await _handler.ExecuteAsync(job.JobId);

        // Assert
        var updatedSession = await _context.Sessions.FindAsync(session.Id);
        updatedSession.Should().NotBeNull();
        updatedSession!.Phase.Should().Be(SessionPhase.Design); // Phase should not change

        var updatedJob = await _context.PhaseTransitionJobs.FindAsync(job.JobId);
        updatedJob.Should().NotBeNull();
        updatedJob!.Status.Should().Be(JobStatus.Failed);
        updatedJob.Error.Should().Contain("is not in Discussion phase");
    }
}
