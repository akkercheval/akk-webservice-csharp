using System.ComponentModel.DataAnnotations;

namespace AkkWebService.DTOs;

/// <summary>Compact tag shown on a cookie cutter.</summary>
public class TagSummaryDto
{
    public int TagId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

public class TagDto : TagSummaryDto
{
    public string? Synonyms { get; set; }
    public int CutterCount { get; set; }
}

/// <summary>Request body for creating or updating a tag.</summary>
public class SaveTagDto
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [AllowedValues("Occasion", "Subject", "Style")]
    public string Category { get; set; } = string.Empty;

    /// <summary>Comma-separated alternate words, for example "Xmas, holiday".</summary>
    [MaxLength(200)]
    public string? Synonyms { get; set; }
}

/// <summary>Request body that replaces the full set of tags on a cutter.</summary>
public class SetCookieCutterTagsDto
{
    [Required]
    public List<int> TagIds { get; set; } = new();
}
