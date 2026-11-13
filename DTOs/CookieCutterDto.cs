namespace AkkWebService.DTOs;

public class CookieCutterDto
{
    public long CookieCutterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal? LengthInches { get; set; }
    public decimal? WidthInches { get; set; }
    public decimal? MaxDimensionInches { get; set; }
    public int MaterialId { get; set; }
    public string Material { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Color { get; set; }
    public bool HasImprint { get; set; }
    public int? ToteId { get; set; }
    public string? ToteLabel { get; set; }
    public int? SetId { get; set; }
    public string? SetName { get; set; }
    public int? SetSortOrder { get; set; }
    public string? Comments { get; set; }
    public DateOnly? DateAcquired { get; set; }
    public string? ImageUrl { get; set; }
    public List<TagSummaryDto> Tags { get; set; } = new();
    /// <summary>Ids of cutters this one is marked as a duplicate of.</summary>
    public List<long> DuplicateOfIds { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
