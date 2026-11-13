using AkkWebService.DTOs;

namespace AkkWebService.Services;

public interface ICookieCutterService
{
    Task<IEnumerable<CookieCutterDto>> GetAllAsync();
    Task<CookieCutterDto?> GetByIdAsync(long id);
    Task<IEnumerable<CookieCutterDto>> SearchByNameAsync(string name);

    /// <summary>Filtered, optionally paged search. Total is the match count before paging.</summary>
    Task<(IReadOnlyList<CookieCutterDto> Items, int Total)> SearchAsync(CookieCutterSearchRequest request);

    /// <exception cref="ArgumentException">A tag id does not exist.</exception>
    Task<CookieCutterDto> CreateAsync(CreateCookieCutterDto dto);

    /// <exception cref="ArgumentException">A tag id does not exist.</exception>
    Task<CookieCutterDto?> UpdateAsync(long id, UpdateCookieCutterDto dto);

    /// <summary>Replaces all tags on a cutter. Returns null if the cutter does not exist.</summary>
    /// <exception cref="ArgumentException">A tag id does not exist.</exception>
    Task<CookieCutterDto?> SetTagsAsync(long id, IEnumerable<int> tagIds);

    Task<bool> DeleteAsync(long id);
}
