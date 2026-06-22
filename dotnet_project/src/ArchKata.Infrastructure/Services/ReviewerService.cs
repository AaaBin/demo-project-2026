using ArchKata.Core.Entities;
using ArchKata.Infrastructure.Data;
using ArchKata.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ArchKata.Infrastructure.Services;

/// <summary>
/// Implementation of reviewer management service.
/// </summary>
public class ReviewerService : IReviewerService
{
    private readonly ArchKataDbContext _context;

    public ReviewerService(ArchKataDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Reviewer> Data, int Total)> GetReviewersAsync(int page, int pageSize)
    {
        var total = await _context.Reviewers.CountAsync();

        var data = await _context.Reviewers
            .OrderBy(r => r.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (data, total);
    }

    public async Task<Reviewer?> GetReviewerByIdAsync(Guid id)
    {
        return await _context.Reviewers.FindAsync(id);
    }

    public async Task<List<Reviewer>> GetAllReviewersAsync()
    {
        return await _context.Reviewers.ToListAsync();
    }

    public async Task<Reviewer> CreateReviewerAsync(string name, string systemPrompt)
    {
        var reviewer = new Reviewer
        {
            ReviewerId = Guid.NewGuid(),
            Name = name,
            SystemPrompt = systemPrompt
        };

        _context.Reviewers.Add(reviewer);
        await _context.SaveChangesAsync();

        return reviewer;
    }

    public async Task<Reviewer?> UpdateReviewerAsync(Guid id, string? name, string? systemPrompt)
    {
        var reviewer = await _context.Reviewers.FindAsync(id);
        if (reviewer == null)
        {
            return null;
        }

        // Apply partial update
        if (name != null) reviewer.Name = name;
        if (systemPrompt != null) reviewer.SystemPrompt = systemPrompt;

        await _context.SaveChangesAsync();

        return reviewer;
    }

    public async Task<bool> DeleteReviewerAsync(Guid id)
    {
        var reviewer = await _context.Reviewers.FindAsync(id);
        if (reviewer == null)
        {
            return false;
        }

        _context.Reviewers.Remove(reviewer);
        await _context.SaveChangesAsync();

        return true;
    }
}
