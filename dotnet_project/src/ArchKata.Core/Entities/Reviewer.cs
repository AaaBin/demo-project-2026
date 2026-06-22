namespace ArchKata.Core.Entities;

/// <summary>
/// Represents an AI reviewer with a specific personality/perspective.
/// </summary>
public class Reviewer
{
    /// <summary>
    /// Unique identifier for the reviewer.
    /// </summary>
    public Guid ReviewerId { get; set; }
    
    /// <summary>
    /// Name of the reviewer.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// System prompt that defines the reviewer's personality and review style.
    /// This is composed into the LLM prompt for reviews and ratings.
    /// </summary>
    public string SystemPrompt { get; set; } = string.Empty;
}
