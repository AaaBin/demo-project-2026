using ArchKata.Core.Enums;

namespace ArchKata.Core.Entities;

/// <summary>
/// Represents a background job for phase transition processing.
/// </summary>
public class PhaseTransitionJob
{
    /// <summary>
    /// Unique identifier for the job (used for status polling).
    /// </summary>
    public Guid JobId { get; set; }
    
    /// <summary>
    /// The session being transitioned.
    /// </summary>
    public Guid SessionId { get; set; }
    
    /// <summary>
    /// Current status of the job.
    /// </summary>
    public JobStatus Status { get; set; }
    
    /// <summary>
    /// Phase the session is transitioning from.
    /// </summary>
    public SessionPhase FromPhase { get; set; }
    
    /// <summary>
    /// Phase the session is transitioning to.
    /// </summary>
    public SessionPhase ToPhase { get; set; }
    
    /// <summary>
    /// Error message if the job failed.
    /// </summary>
    public string? Error { get; set; }
    
    /// <summary>
    /// Timestamp when the job was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
    
    /// <summary>
    /// Timestamp when the job started processing.
    /// </summary>
    public DateTime? StartedAt { get; set; }
    
    /// <summary>
    /// Timestamp when the job completed (success or failure).
    /// </summary>
    public DateTime? CompletedAt { get; set; }
    
    /// <summary>
    /// Timestamp when the job was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Represents the status of a background job.
/// </summary>
public enum JobStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}
