using AkkWebService.Data;
using AkkWebService.DTOs;
using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Services;

public interface IToteService
{
    Task<IEnumerable<ToteDto>> GetAllAsync();
    Task<ToteDto?> GetByIdAsync(int id);
    /// <exception cref="DbUpdateException">The label already exists.</exception>
    Task<ToteDto> CreateAsync(SaveToteDto dto);
    /// <exception cref="DbUpdateException">The label already exists.</exception>
    Task<ToteDto?> UpdateAsync(int id, SaveToteDto dto);
    /// <exception cref="DbUpdateException">Cutters are still stored in this tote.</exception>
    Task<bool> DeleteAsync(int id);
}

public class ToteService : IToteService
{
    private readonly AkkDbContext _context;

    public ToteService(AkkDbContext context)
    {
        _context = context;
    }

    private IQueryable<ToteDto> Projection() =>
        _context.Totes.AsNoTracking().Select(t => new ToteDto
        {
            ToteId = t.ToteId,
            Label = t.Label,
            Location = t.Location,
            Notes = t.Notes,
            ImageUrl = t.ImageUrl,
            CutterCount = _context.CookieCutters.Count(c => c.ToteId == t.ToteId)
        });

    public async Task<IEnumerable<ToteDto>> GetAllAsync() =>
        await Projection().OrderBy(t => t.Label).ToListAsync();

    public Task<ToteDto?> GetByIdAsync(int id) =>
        Projection().FirstOrDefaultAsync(t => t.ToteId == id);

    public async Task<ToteDto> CreateAsync(SaveToteDto dto)
    {
        var entity = new Tote();
        Apply(entity, dto);
        _context.Totes.Add(entity);
        await _context.SaveChangesAsync();
        return (await GetByIdAsync(entity.ToteId))!;
    }

    public async Task<ToteDto?> UpdateAsync(int id, SaveToteDto dto)
    {
        var entity = await _context.Totes.FindAsync(id);
        if (entity is null) return null;

        Apply(entity, dto);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.Totes.FindAsync(id);
        if (entity is null) return false;

        _context.Totes.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    private static void Apply(Tote entity, SaveToteDto dto)
    {
        entity.Label = dto.Label.Trim();
        entity.Location = dto.Location;
        entity.Notes = dto.Notes;
        entity.ImageUrl = dto.ImageUrl;
    }
}
