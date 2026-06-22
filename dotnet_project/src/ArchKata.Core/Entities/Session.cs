using ArchKata.Core.Enums;

namespace ArchKata.Core.Entities;

/// <summary>
/// Represents a user's practice session for a specific kata.
/// Manages the entire workflow from design to rating.
/// </summary>
public class Session
{
    /// <summary>
    /// Unique identifier for the session.
    /// </summary>
    public Guid Id { get; set; }
    
    /// <summary>
    /// ID of the user who owns this session.
    /// </summary>
    public Guid UserId { get; set; }
    
    /// <summary>
    /// Current phase of the session workflow.
    /// </summary>
    public SessionPhase Phase { get; set; }
    
    /// <summary>
    /// The kata being practiced in this session.
    /// </summary>
    public Kata Kata { get; set; } = null!;
    
    /// <summary>
    /// Versioned design snapshots (append-only).
    /// </summary>
    public List<SessionDesign> Design { get; set; } = new();
    
    /// <summary>
    /// Reviews from AI reviewers.
    /// </summary>
    public List<SessionReview> Reviews { get; set; } = new();
    
    /// <summary>
    /// Timestamp when the session was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
