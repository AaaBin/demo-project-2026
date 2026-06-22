namespace ArchKata.Core.Enums;

/// <summary>
/// Represents the phase of a session in the architecture kata workflow.
/// </summary>
public enum SessionPhase
{
    /// <summary>
    /// Initial phase where user designs the architecture.
    /// </summary>
    Design,
    
    /// <summary>
    /// Interim phase where AI reviewers examine the design (auto-advances to Discussion).
    /// </summary>
    Review,
    
    /// <summary>
    /// Phase where user discusses the design with AI reviewers.
    /// </summary>
    Discussion,
    
    /// <summary>
    /// Phase where user revises the design based on feedback.
    /// </summary>
    Revision,
    
    /// <summary>
    /// Interim phase where AI reviewers rate the final design (auto-completes session).
    /// </summary>
    Rating,
    
    /// <summary>
    /// Final phase when the session is complete.
    /// </summary>
    Complete
}
