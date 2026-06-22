namespace ArchKata.Core.Entities;

/// <summary>
/// Represents a review of a session design by a specific reviewer.
/// </summary>
public class SessionReview
{
    /// <summary>
    /// Sequence number within the session's reviews.
    /// </summary>
    public int Seq { get; set; }
    
    /// <summary>
    /// Snapshot of the reviewer who provided this review.
    /// </summary>
    public ReviewerSnapshot Reviewer { get; set; } = null!;
    
    /// <summary>
    /// The review content/comments from the reviewer.
    /// </summary>
    public string Review { get; set; } = string.Empty;
    
    /// <summary>
    /// Discussion messages between user and reviewer.
    /// </summary>
    public List<DiscussMessage> Discuss { get; set; } = new();
    
    /// <summary>
    /// Rating given by the reviewer (0-10).
    /// </summary>
    public int Rating { get; set; }
}
