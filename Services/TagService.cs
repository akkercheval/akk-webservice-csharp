using AkkWebService.Data;
using AkkWebService.DTOs;
using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Services;

public interface ITagService
{
    /// <param name="category">Optional filter: Occasion, Subject, or Style.</param>
    Task<IEnumerable<TagDto>> GetAllAsync(string? category);
    Task<TagDto?> GetByIdAsync(int id);
    /// <exception cref="DbUpdateException">The name already exists.</exception>
    Task<TagDto> CreateAsync(SaveTagDto dto);
    /// <exception cref="DbUpdateException">The name already exists.</exception>
    Task<TagDto?> UpdateAsync(int id, SaveTagDto dto);
    /// <summary>Deletes the tag and removes it from every cutter that has it.</summary>
    Task<bool> DeleteAsync(int id);
}

public class TagService : ITagService
{
    private readonly AkkDbContext _context;

    public TagService(AkkDbContext context)
    {
        _context = context;
    }

    private IQueryable<TagDto> Projection() =>
        _context.Tags.AsNoTracking().Select(t => new TagDto
        {
            TagId = t.TagId,
            Name = t.Name,
            Category = t.Category,
            Synonyms = t.Synonyms,
            CutterCount = _context.CookieCutterTags.Count(ct => ct.TagId == t.TagId)
        });

    public async Task<IEnumerable<TagDto>> GetAllAsync(string? category)
    {
        var query = Projection();
        if (!string.IsNullOrWhiteSpace(category))
        {
            var wanted = category.Trim();
            query = query.Where(t => t.Category == wanted);
        }

        return await query.OrderBy(t => t.Category).ThenBy(t => t.Name).ToListAsync();
    }

    public Task<TagDto?> GetByIdAsync(int id) =>
        Projection().FirstOrDefaultAsync(t => t.TagId == id);

    public async Task<TagDto> CreateAsync(SaveTagDto dto)
    {
        var entity = new Tag();
        Apply(entity, dto);
        _context.Tags.Add(entity);
        await _context.SaveChangesAsync();
        return (await GetByIdAsync(entity.TagId))!;
    }

    public async Task<TagDto?> UpdateAsync(int id, SaveTagDto dto)
    {
        var entity = await _context.Tags.FindAsync(id);
        if (entity is null) return null;

        Apply(entity, dto);
        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        // Tag links are removed by the database (ON DELETE CASCADE).
        var deleted = await _context.Tags.Where(t => t.TagId == id).ExecuteDeleteAsync();
        return deleted > 0;
    }

    private static void Apply(Tag entity, SaveTagDto dto)
    {
        entity.Name = dto.Name.Trim();
        entity.Category = dto.Category;
        entity.Synonyms = string.IsNullOrWhiteSpace(dto.Synonyms) ? null : dto.Synonyms.Trim();
    }
}
