using AkkWebService.Data;
using AkkWebService.DTOs;
using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Services;

public interface IDuplicateService
{
    /// <param name="cookieCutterId">If supplied, only pairs that include this cutter.</param>
    Task<IEnumerable<DuplicatePairDto>> GetAllAsync(long? cookieCutterId);

    /// <exception cref="ArgumentException">Same id twice, or a cutter does not exist.</exception>
    /// <exception cref="InvalidOperationException">The pair is already recorded.</exception>
    Task<DuplicatePairDto> CreateAsync(CreateDuplicateDto dto);

    /// <summary>Removes the pair in either order. Returns false if it was not recorded.</summary>
    Task<bool> DeleteAsync(long idA, long idB);
}

public class DuplicateService : IDuplicateService
{
    private readonly AkkDbContext _context;

    public DuplicateService(AkkDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<DuplicatePairDto>> GetAllAsync(long? cookieCutterId)
    {
        var query = _context.CookieCutterDuplicates.AsNoTracking().AsQueryable();
        if (cookieCutterId.HasValue)
        {
            var id = cookieCutterId.Value;
            query = query.Where(d => d.CookieCutterIdA == id || d.CookieCutterIdB == id);
        }

        var pairs = await query
            .OrderBy(d => d.CookieCutterIdA).ThenBy(d => d.CookieCutterIdB)
            .Select(d => new DuplicatePairDto
            {
                First = new DuplicateCutterDto
                {
                    CookieCutterId = d.CookieCutterA.CookieCutterId,
                    Name = d.CookieCutterA.Name,
                    ImageUrl = d.CookieCutterA.ImageUrl,
                    ToteLabel = d.CookieCutterA.Tote != null ? d.CookieCutterA.Tote.Label : null
                },
                Second = new DuplicateCutterDto
                {
                    CookieCutterId = d.CookieCutterB.CookieCutterId,
                    Name = d.CookieCutterB.Name,
                    ImageUrl = d.CookieCutterB.ImageUrl,
                    ToteLabel = d.CookieCutterB.Tote != null ? d.CookieCutterB.Tote.Label : null
                }
            })
            .ToListAsync();

        return pairs;
    }

    public async Task<DuplicatePairDto> CreateAsync(CreateDuplicateDto dto)
    {
        if (dto.CookieCutterIdA == dto.CookieCutterIdB)
            throw new ArgumentException("A cookie cutter cannot be a duplicate of itself.");

        // Stored once per pair, smaller id first (the database enforces this too).
        var low = Math.Min(dto.CookieCutterIdA, dto.CookieCutterIdB);
        var high = Math.Max(dto.CookieCutterIdA, dto.CookieCutterIdB);

        var existing = await _context.CookieCutters
            .Where(c => c.CookieCutterId == low || c.CookieCutterId == high)
            .CountAsync();
        if (existing != 2)
            throw new ArgumentException("Both cookie cutters must exist.");

        if (await _context.CookieCutterDuplicates.AnyAsync(d => d.CookieCutterIdA == low && d.CookieCutterIdB == high))
            throw new InvalidOperationException("These cookie cutters are already marked as duplicates.");

        _context.CookieCutterDuplicates.Add(new CookieCutterDuplicate
        {
            CookieCutterIdA = low,
            CookieCutterIdB = high
        });
        await _context.SaveChangesAsync();

        return (await GetAllAsync(low)).First(p => p.Second.CookieCutterId == high || p.First.CookieCutterId == high);
    }

    public async Task<bool> DeleteAsync(long idA, long idB)
    {
        var low = Math.Min(idA, idB);
        var high = Math.Max(idA, idB);

        var deleted = await _context.CookieCutterDuplicates
            .Where(d => d.CookieCutterIdA == low && d.CookieCutterIdB == high)
            .ExecuteDeleteAsync();

        return deleted > 0;
    }
}
