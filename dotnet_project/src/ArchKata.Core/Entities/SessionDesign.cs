namespace ArchKata.Core.Entities;

/// <summary>
/// Represents a versioned snapshot of a session's architecture design.
/// </summary>
public class SessionDesign
{
    /// <summary>
    /// Sequence number for this design version (auto-incrementing).
    /// </summary>
    public int Seq { get; set; }
    
    /// <summary>
    /// Full content of the design at this version.
    /// </summary>
    public string Content { get; set; } = string.Empty;
}
