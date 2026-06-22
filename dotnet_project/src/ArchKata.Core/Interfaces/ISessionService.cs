using ArchKata.Core.Entities;
using ArchKata.Core.Enums;

namespace ArchKata.Core.Interfaces;

/// <summary>
/// Service interface for Session management operations.
/// </summary>
public interface ISessionService
{
    /// <summary>
    /// Get a list of sessions for the current user with pagination.
    /// </summary>
    Task<(List<SessionSummary> Data, int Total)> GetSessionsAsync(Guid userId, int page, int pageSize);
    
    /// <summary>
    /// Get a single session by ID (with full details).
    /// </summary>
    Task<Session?> GetSessionByIdAsync(Guid sessionId, Guid userId);
    
    /// <summary>
    /// Create a new session for a kata.
    /// </summary>
    Task<Session> CreateSessionAsync(Guid userId, Guid kataId);
    
    /// <summary>
    /// Update the design of a session (append-only versioning).
    /// </summary>
    Task<SessionDesign?> UpdateDesignAsync(Guid sessionId, Guid userId, string content);
    
    /// <summary>
    /// Trigger a phase transition (enqueues background job).
    /// </summary>
    Task<Guid?> TriggerPhaseTransitionAsync(Guid sessionId, Guid userId);
    
    /// <summary>
    /// Add a user message to a discussion.
    /// </summary>
    Task<bool> AddUserMessageAsync(Guid sessionId, Guid userId, int reviewSeq, string message);
    
    /// <summary>
    /// Add a reviewer response to a discussion.
    /// </summary>
    Task<bool> AddReviewerMessageAsync(Guid sessionId, int reviewSeq, string message);
    
    /// <summary>
    /// Get the details of a phase transition job.
    /// </summary>
    Task<JobDetails?> GetJobDetailsAsync(Guid jobId);
}

/// <summary>
/// Summary view of a session (without reviews and discussions).
/// </summary>
public class SessionSummary
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public SessionPhase Phase { get; set; }
    public Kata Kata { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Represents details of a phase transition job.
/// </summary>
public class JobDetails
{
    public Guid JobId { get; set; }
    public Guid SessionId { get; set; }
    public JobStatus Status { get; set; }
    public SessionPhase CurrentPhase { get; set; }
    public SessionPhase FromPhase { get; set; }
    public SessionPhase ToPhase { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
