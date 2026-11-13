using AkkWebService.Data;
using AkkWebService.DTOs;
using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Services;

public interface ICookieCutterSetService
{
    Task<IEnumerable<CookieCutterSetDto>> GetAllAsync();
    /// <summary>Returns the set with its member cutters in set order.</summary>
    Task<CookieCutterSetDetailDto?> GetByIdAsync(int id);
    Task<CookieCutterSetDto> CreateAsync(SaveCookieCutterSetDto dto);
    Task<CookieCutterSetDto?> UpdateAsync(int id, SaveCookieCutterSetDto dto);
    /// <summary>Deletes the set. Its cutters are kept and simply become ungrouped.</summary>
    Task<bool> DeleteAsync(int id);
}

public class CookieCutterSetService : ICookieCutterSetService
{
    private readonly AkkDbContext _context;
    private readonly ICookieCutterService _cutters;

    public CookieCutterSetService(AkkDbContext context, ICookieCutterService cutters)
    {
        _context = context;
        _cutters = cutters;
    }

    private IQueryable<CookieCutterSetDto> Projection() =>
        _context.CookieCutterSets.AsNoTracking().Select(s => new CookieCutterSetDto
        {
            SetId = s.SetId,
            Name = s.Name,
            Comments = s.Comments,
            CutterCount = _context.CookieCutters.Count(c => c.SetId == s.SetId)
        });

    public async Task<IEnumerable<CookieCutterSetDto>> GetAllAsync() =>
        await Projection().OrderBy(s => s.Name).ToListAsync();

    public async Task<CookieCutterSetDetailDto?> GetByIdAsync(int id)
    {
        var set = await Projection().FirstOrDefaultAsync(s => s.SetId == id);
        if (set is null) return null;

        var (members, _) = await _cutters.SearchAsync(new CookieCutterSearchRequest { SetId = id });

        return new CookieCutterSetDetailDto
        {
            SetId = set.SetId,
            Name = set.Name,
            Comments = set.Comments,
            CutterCount = set.CutterCount,
            Cutters = members.ToList()
        };
    }

    public async Task<CookieCutterSetDto> CreateAsync(SaveCookieCutterSetDto dto)
    {
        var entity = new CookieCutterSet { Name = dto.Name.Trim(), Comments = dto.Comments };
        _context.CookieCutterSets.Add(entity);
        await _context.SaveChangesAsync();
        return (await Projection().FirstAsync(s => s.SetId == entity.SetId));
    }

    public async Task<CookieCutterSetDto?> UpdateAsync(int id, SaveCookieCutterSetDto dto)
    {
        var entity = await _context.CookieCutterSets.FindAsync(id);
        if (entity is null) return null;

        entity.Name = dto.Name.Trim();
        entity.Comments = dto.Comments;
        await _context.SaveChangesAsync();
        return await Projection().FirstAsync(s => s.SetId == id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        // Direct DELETE; the TR_CookieCutterSets_Delete trigger ungroups the cutters first.
        var deleted = await _context.CookieCutterSets.Where(s => s.SetId == id).ExecuteDeleteAsync();
        return deleted > 0;
    }
}
