namespace ArchKata.Core.Entities;

/// <summary>
/// Represents a snapshot of reviewer information at the time of review.
/// This is a value object stored as part of the SessionReview.
/// </summary>
public class ReviewerSnapshot
{
    /// <summary>
    /// ID of the original reviewer.
    /// </summary>
    public Guid ReviewerId { get; set; }
    
    /// <summary>
    /// Name of the reviewer at the time of review.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// System prompt of the reviewer at the time of review.
    /// </summary>
    public string SystemPrompt { get; set; } = string.Empty;
}
