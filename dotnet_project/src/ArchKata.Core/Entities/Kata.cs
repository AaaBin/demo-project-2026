namespace ArchKata.Core.Entities;

/// <summary>
/// Represents an architecture kata (challenge/exercise).
/// </summary>
public class Kata
{
    /// <summary>
    /// Unique identifier for the kata.
    /// </summary>
    public Guid Id { get; set; }
    
    /// <summary>
    /// Name of the kata.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Brief introduction/description of the kata.
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Scenario description providing context.
    /// </summary>
    public string Story { get; set; } = string.Empty;
    
    /// <summary>
    /// Requirements that the architecture must satisfy.
    /// </summary>
    public string Requirement { get; set; } = string.Empty;
    
    /// <summary>
    /// Constraints that must be respected in the design.
    /// </summary>
    public string Constraint { get; set; } = string.Empty;
}
