using AkkWebService.Data;
using AkkWebService.DTOs;
using AkkWebService.Models;
using Microsoft.EntityFrameworkCore;

namespace AkkWebService.Services;

public class CookieCutterService : ICookieCutterService
{
    private const int MaxPageSize = 500;

    private readonly AkkDbContext _context;

    public CookieCutterService(AkkDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<CookieCutterDto>> GetAllAsync()
    {
        var (items, _) = await SearchAsync(new CookieCutterSearchRequest());
        return items;
    }

    public async Task<CookieCutterDto?> GetByIdAsync(long id)
    {
        var entity = await WithDetails(_context.CookieCutters.AsNoTracking())
            .FirstOrDefaultAsync(c => c.CookieCutterId == id);
        if (entity is null) return null;

        var duplicates = await LoadDuplicateIdsAsync(new[] { id });
        return MapToDto(entity, duplicates);
    }

    public async Task<IEnumerable<CookieCutterDto>> SearchByNameAsync(string name)
    {
        var (items, _) = await SearchAsync(new CookieCutterSearchRequest { Name = name });
        return items;
    }

    public async Task<(IReadOnlyList<CookieCutterDto> Items, int Total)> SearchAsync(
        CookieCutterSearchRequest request)
    {
        var query = _context.CookieCutters.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = request.Name.Trim();
            query = query.Where(c => c.Name.Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var q = request.Q.Trim();
            var matchingTagIds = await FindTagIdsAsync(q, exact: false);
            query = query.Where(c =>
                c.Name.Contains(q) ||
                (c.Brand != null && c.Brand.Contains(q)) ||
                (c.Color != null && c.Color.Contains(q)) ||
                (c.Comments != null && c.Comments.Contains(q)) ||
                c.CookieCutterTags.Any(t => matchingTagIds.Contains(t.TagId)));
        }

        // Each requested tag must be present (AND across tags).
        foreach (var tagId in (request.TagIds ?? new List<int>()).Distinct())
        {
            var id = tagId;
            query = query.Where(c => c.CookieCutterTags.Any(t => t.TagId == id));
        }

        foreach (var tagName in (request.Tags ?? new List<string>())
                     .Where(t => !string.IsNullOrWhiteSpace(t))
                     .Select(t => t.Trim())
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            // A name can match several tags through synonyms; any of them satisfies it.
            var ids = await FindTagIdsAsync(tagName, exact: true);
            query = query.Where(c => c.CookieCutterTags.Any(t => ids.Contains(t.TagId)));
        }

        if (request.MinSize.HasValue)
            query = query.Where(c => c.MaxDimensionInches >= request.MinSize.Value);
        if (request.MaxSize.HasValue)
            query = query.Where(c => c.MaxDimensionInches <= request.MaxSize.Value);
        if (request.MaterialId.HasValue)
            query = query.Where(c => c.MaterialId == request.MaterialId.Value);
        if (!string.IsNullOrWhiteSpace(request.Color))
        {
            var color = request.Color.Trim();
            query = query.Where(c => c.Color == color);
        }
        if (request.HasImprint.HasValue)
            query = query.Where(c => c.HasImprint == request.HasImprint.Value);
        if (request.ToteId.HasValue)
            query = query.Where(c => c.ToteId == request.ToteId.Value);
        if (request.SetId.HasValue)
            query = query.Where(c => c.SetId == request.SetId.Value);
        if (request.HasDuplicates.HasValue)
        {
            var wanted = request.HasDuplicates.Value;
            query = query.Where(c =>
                _context.CookieCutterDuplicates.Any(d =>
                    d.CookieCutterIdA == c.CookieCutterId || d.CookieCutterIdB == c.CookieCutterId) == wanted);
        }

        var total = await query.CountAsync();

        // Members of a set read best in set order; everything else sorts by name.
        IQueryable<CookieCutter> ordered = request.SetId.HasValue
            ? query.OrderBy(c => c.SetSortOrder).ThenBy(c => c.Name).ThenBy(c => c.CookieCutterId)
            : query.OrderBy(c => c.Name).ThenBy(c => c.CookieCutterId);

        if (request.PageSize.HasValue)
        {
            var pageSize = Math.Clamp(request.PageSize.Value, 1, MaxPageSize);
            var page = Math.Max(request.Page, 1);
            ordered = ordered.Skip((page - 1) * pageSize).Take(pageSize);
        }

        var entities = await WithDetails(ordered).ToListAsync();
        var duplicates = await LoadDuplicateIdsAsync(entities.Select(e => e.CookieCutterId).ToList());

        return (entities.Select(e => MapToDto(e, duplicates)).ToList(), total);
    }

    public async Task<CookieCutterDto> CreateAsync(CreateCookieCutterDto dto)
    {
        var tagIds = await ValidateTagIdsAsync(dto.TagIds);

        var entity = new CookieCutter
        {
            Name = dto.Name,
            LengthInches = dto.LengthInches,
            WidthInches = dto.WidthInches,
            MaterialId = dto.MaterialId,
            Brand = dto.Brand,
            Color = dto.Color,
            HasImprint = dto.HasImprint,
            ToteId = dto.ToteId,
            SetId = dto.SetId,
            SetSortOrder = dto.SetSortOrder,
            Comments = dto.Comments,
            DateAcquired = dto.DateAcquired,
            ImageUrl = dto.ImageUrl
        };

        foreach (var tagId in tagIds)
            entity.CookieCutterTags.Add(new CookieCutterTag { TagId = tagId });

        _context.CookieCutters.Add(entity);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(entity.CookieCutterId))!;
    }

    public async Task<CookieCutterDto?> UpdateAsync(long id, UpdateCookieCutterDto dto)
    {
        var entity = await _context.CookieCutters.FindAsync(id);
        if (entity is null) return null;

        var tagIds = dto.TagIds is null ? null : await ValidateTagIdsAsync(dto.TagIds);

        entity.Name = dto.Name;
        entity.LengthInches = dto.LengthInches;
        entity.WidthInches = dto.WidthInches;
        entity.MaterialId = dto.MaterialId;
        entity.Brand = dto.Brand;
        entity.Color = dto.Color;
        entity.HasImprint = dto.HasImprint;
        entity.ToteId = dto.ToteId;
        entity.SetId = dto.SetId;
        entity.SetSortOrder = dto.SetSortOrder;
        entity.Comments = dto.Comments;
        entity.DateAcquired = dto.DateAcquired;
        entity.ImageUrl = dto.ImageUrl;

        if (tagIds is not null)
            await ReplaceTagsAsync(id, tagIds);

        await _context.SaveChangesAsync();

        return await GetByIdAsync(id);
    }

    public async Task<CookieCutterDto?> SetTagsAsync(long id, IEnumerable<int> tagIds)
    {
        if (!await _context.CookieCutters.AnyAsync(c => c.CookieCutterId == id))
            return null;

        var validated = await ValidateTagIdsAsync(tagIds.ToList());
        await ReplaceTagsAsync(id, validated);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(long id)
    {
        // Runs as a direct DELETE. The database removes tag links (cascade) and
        // duplicate-pair rows (TR_CookieCutters_Delete) for this cutter.
        var deleted = await _context.CookieCutters
            .Where(c => c.CookieCutterId == id)
            .ExecuteDeleteAsync();

        return deleted > 0;
    }

    // ---- helpers -------------------------------------------------------------

    private static IQueryable<CookieCutter> WithDetails(IQueryable<CookieCutter> query) =>
        query
            .Include(c => c.Material)
            .Include(c => c.Tote)
            .Include(c => c.Set)
            .Include(c => c.CookieCutterTags).ThenInclude(t => t.Tag)
            .AsSplitQuery();

    /// <summary>
    /// Finds tags matching a search term by name or by one of their synonyms. The tag table
    /// is small, so this is done in memory to get exact synonym matching.
    /// </summary>
    private async Task<List<int>> FindTagIdsAsync(string term, bool exact)
    {
        var tags = await _context.Tags.AsNoTracking().ToListAsync();

        bool Matches(string candidate) => exact
            ? candidate.Equals(term, StringComparison.OrdinalIgnoreCase)
            : candidate.Contains(term, StringComparison.OrdinalIgnoreCase);

        return tags
            .Where(t => Matches(t.Name) || SplitSynonyms(t.Synonyms).Any(Matches))
            .Select(t => t.TagId)
            .ToList();
    }

    private static IEnumerable<string> SplitSynonyms(string? synonyms) =>
        (synonyms ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private async Task<List<int>> ValidateTagIdsAsync(IEnumerable<int>? tagIds)
    {
        var distinct = (tagIds ?? Enumerable.Empty<int>()).Distinct().ToList();
        if (distinct.Count == 0) return distinct;

        var found = await _context.Tags.CountAsync(t => distinct.Contains(t.TagId));
        if (found != distinct.Count)
            throw new ArgumentException("One or more tag ids do not exist.");

        return distinct;
    }

    private async Task ReplaceTagsAsync(long cookieCutterId, List<int> wanted)
    {
        var existing = await _context.CookieCutterTags
            .Where(t => t.CookieCutterId == cookieCutterId)
            .ToListAsync();

        _context.CookieCutterTags.RemoveRange(existing.Where(t => !wanted.Contains(t.TagId)));

        var have = existing.Select(t => t.TagId).ToHashSet();
        foreach (var tagId in wanted.Where(t => !have.Contains(t)))
            _context.CookieCutterTags.Add(new CookieCutterTag { CookieCutterId = cookieCutterId, TagId = tagId });
    }

    /// <summary>Maps each cutter id to the ids of the cutters it is paired with as a duplicate.</summary>
    private async Task<Dictionary<long, List<long>>> LoadDuplicateIdsAsync(IReadOnlyCollection<long> ids)
    {
        var result = new Dictionary<long, List<long>>();
        if (ids.Count == 0) return result;

        var pairs = await _context.CookieCutterDuplicates
            .AsNoTracking()
            .Where(d => ids.Contains(d.CookieCutterIdA) || ids.Contains(d.CookieCutterIdB))
            .ToListAsync();

        foreach (var pair in pairs)
        {
            AddLink(result, pair.CookieCutterIdA, pair.CookieCutterIdB);
            AddLink(result, pair.CookieCutterIdB, pair.CookieCutterIdA);
        }

        return result;

        static void AddLink(Dictionary<long, List<long>> map, long from, long to)
        {
            if (!map.TryGetValue(from, out var list))
                map[from] = list = new List<long>();
            list.Add(to);
        }
    }

    private static CookieCutterDto MapToDto(CookieCutter entity, Dictionary<long, List<long>> duplicates)
    {
        return new CookieCutterDto
        {
            CookieCutterId = entity.CookieCutterId,
            Name = entity.Name,
            LengthInches = entity.LengthInches,
            WidthInches = entity.WidthInches,
            MaxDimensionInches = entity.MaxDimensionInches,
            MaterialId = entity.MaterialId,
            Material = entity.Material.Name,
            Brand = entity.Brand,
            Color = entity.Color,
            HasImprint = entity.HasImprint,
            ToteId = entity.ToteId,
            ToteLabel = entity.Tote?.Label,
            SetId = entity.SetId,
            SetName = entity.Set?.Name,
            SetSortOrder = entity.SetSortOrder,
            Comments = entity.Comments,
            DateAcquired = entity.DateAcquired,
            ImageUrl = entity.ImageUrl,
            Tags = entity.CookieCutterTags
                .Select(t => new TagSummaryDto
                {
                    TagId = t.Tag.TagId,
                    Name = t.Tag.Name,
                    Category = t.Tag.Category
                })
                .OrderBy(t => t.Category).ThenBy(t => t.Name)
                .ToList(),
            DuplicateOfIds = duplicates.TryGetValue(entity.CookieCutterId, out var dups)
                ? dups.OrderBy(d => d).ToList()
                : new List<long>(),
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
