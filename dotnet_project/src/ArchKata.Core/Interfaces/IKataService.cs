using ArchKata.Core.Entities;

namespace ArchKata.Core.Interfaces;

/// <summary>
/// Service interface for Kata management operations.
/// </summary>
public interface IKataService
{
    /// <summary>
    /// Get a list of katas with optional filtering and pagination.
    /// </summary>
    Task<(List<Kata> Data, int Total)> GetKatasAsync(string? nameFilter, int page, int pageSize);
    
    /// <summary>
    /// Get a kata by ID.
    /// </summary>
    Task<Kata?> GetKataByIdAsync(Guid id);
    
    /// <summary>
    /// Create a new kata (admin only).
    /// </summary>
    Task<Kata> CreateKataAsync(string name, string description, string story, string requirement, string constraint);
    
    /// <summary>
    /// Update an existing kata (admin only).
    /// </summary>
    Task<Kata?> UpdateKataAsync(Guid id, string? description, string? story, string? requirement, string? constraint);
    
    /// <summary>
    /// Delete a kata (admin only).
    /// </summary>
    Task<bool> DeleteKataAsync(Guid id);
}
