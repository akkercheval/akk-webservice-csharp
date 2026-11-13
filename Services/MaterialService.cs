using AkkWebService.Data;
using AkkWebService.DTOs;
using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Services;

public interface IMaterialService
{
    Task<IEnumerable<MaterialDto>> GetAllAsync();
    Task<MaterialDto?> GetByIdAsync(int id);
    /// <exception cref="DbUpdateException">The name already exists.</exception>
    Task<MaterialDto> CreateAsync(SaveMaterialDto dto);
    /// <exception cref="DbUpdateException">The name already exists.</exception>
    Task<MaterialDto?> UpdateAsync(int id, SaveMaterialDto dto);
    /// <exception cref="DbUpdateException">Cutters still use this material.</exception>
    Task<bool> DeleteAsync(int id);
}

public class MaterialService : IMaterialService
{
    private readonly AkkDbContext _context;

    public MaterialService(AkkDbContext context)
    {
        _context = context;
    }

    private IQueryable<MaterialDto> Projection() =>
        _context.Materials.AsNoTracking().Select(m => new MaterialDto
        {
            MaterialId = m.MaterialId,
            Name = m.Name,
            CutterCount = _context.CookieCutters.Count(c => c.MaterialId == m.MaterialId)
        });

    public async Task<IEnumerable<MaterialDto>> GetAllAsync() =>
        await Projection().OrderBy(m => m.Name).ToListAsync();

    public Task<MaterialDto?> GetByIdAsync(int id) =>
        Projection().FirstOrDefaultAsync(m => m.MaterialId == id);

    public async Task<MaterialDto> CreateAsync(SaveMaterialDto dto)
    {
        var entity = new Material { Name = dto.Name.Trim() };
        _context.Materials.Add(entity);
        await _context.SaveChangesAsync();
        return (await GetByIdAsync(entity.MaterialId))!;
    }

    public async Task<MaterialDto?> UpdateAsync(int id, SaveMaterialDto dto)
    {
        var entity = await _context.Materials.FindAsync(id);
        if (entity is null) return null;

        entity.Name = dto.Name.Trim();
        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await _context.Materials.FindAsync(id);
        if (entity is null) return false;

        _context.Materials.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }
}
