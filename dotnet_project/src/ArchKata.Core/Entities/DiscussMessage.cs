using ArchKata.Core.Enums;

namespace ArchKata.Core.Entities;

/// <summary>
/// Represents a single message in a discussion between user and reviewer.
/// </summary>
public class DiscussMessage
{
    /// <summary>
    /// Sequence number within the discussion (auto-incrementing).
    /// </summary>
    public int Seq { get; set; }
    
    /// <summary>
    /// Role of the message sender (User or Reviewer).
    /// </summary>
    public MessageRole Role { get; set; }
    
    /// <summary>
    /// Content of the message.
    /// </summary>
    public string Message { get; set; } = string.Empty;
    
    /// <summary>
    /// Timestamp when the message was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
