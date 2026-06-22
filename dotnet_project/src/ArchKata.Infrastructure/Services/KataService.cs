using ArchKata.Core.Entities;
using ArchKata.Infrastructure.Data;
using ArchKata.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ArchKata.Infrastructure.Services;

/// <summary>
/// Implementation of kata management service.
/// </summary>
public class KataService : IKataService
{
    private readonly ArchKataDbContext _context;

    public KataService(ArchKataDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Kata> Data, int Total)> GetKatasAsync(string? nameFilter, int page, int pageSize)
    {
        var query = _context.Katas.AsQueryable();

        // Apply name filter
        if (!string.IsNullOrWhiteSpace(nameFilter))
        {
            query = query.Where(k => k.Name.Contains(nameFilter));
        }

        var total = await query.CountAsync();

        // Apply pagination
        var data = await query
            .OrderBy(k => k.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (data, total);
    }

    public async Task<Kata?> GetKataByIdAsync(Guid id)
    {
        return await _context.Katas.FindAsync(id);
    }

    public async Task<Kata> CreateKataAsync(string name, string description, string story, string requirement, string constraint)
    {
        var kata = new Kata
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Story = story,
            Requirement = requirement,
            Constraint = constraint
        };

        _context.Katas.Add(kata);
        await _context.SaveChangesAsync();

        return kata;
    }

    public async Task<Kata?> UpdateKataAsync(Guid id, string? description, string? story, string? requirement, string? constraint)
    {
        var kata = await _context.Katas.FindAsync(id);
        if (kata == null)
        {
            return null;
        }

        // Apply partial update
        if (description != null) kata.Description = description;
        if (story != null) kata.Story = story;
        if (requirement != null) kata.Requirement = requirement;
        if (constraint != null) kata.Constraint = constraint;

        await _context.SaveChangesAsync();

        return kata;
    }

    public async Task<bool> DeleteKataAsync(Guid id)
    {
        var kata = await _context.Katas.FindAsync(id);
        if (kata == null)
        {
            return false;
        }

        _context.Katas.Remove(kata);
        await _context.SaveChangesAsync();

        return true;
    }
}
