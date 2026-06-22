using ArchKata.Core.Entities;

namespace ArchKata.Core.Interfaces;

/// <summary>
/// Service interface for Reviewer management operations.
/// </summary>
public interface IReviewerService
{
    /// <summary>
    /// Get a list of reviewers with pagination.
    /// </summary>
    Task<(List<Reviewer> Data, int Total)> GetReviewersAsync(int page, int pageSize);
    
    /// <summary>
    /// Get a reviewer by ID.
    /// </summary>
    Task<Reviewer?> GetReviewerByIdAsync(Guid id);
    
    /// <summary>
    /// Get all reviewers (for internal use in session reviews).
    /// </summary>
    Task<List<Reviewer>> GetAllReviewersAsync();
    
    /// <summary>
    /// Create a new reviewer (admin only).
    /// </summary>
    Task<Reviewer> CreateReviewerAsync(string name, string systemPrompt);
    
    /// <summary>
    /// Update an existing reviewer (admin only).
    /// </summary>
    Task<Reviewer?> UpdateReviewerAsync(Guid id, string? name, string? systemPrompt);
    
    /// <summary>
    /// Delete a reviewer (admin only).
    /// </summary>
    Task<bool> DeleteReviewerAsync(Guid id);
}
