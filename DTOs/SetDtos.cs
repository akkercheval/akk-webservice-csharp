using System.ComponentModel.DataAnnotations;

namespace AkkWebService.DTOs;

public class CookieCutterSetDto
{
    public int SetId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public int CutterCount { get; set; }
}

/// <summary>A set together with its member cutters, ordered by SetSortOrder.</summary>
public class CookieCutterSetDetailDto : CookieCutterSetDto
{
    public List<CookieCutterDto> Cutters { get; set; } = new();
}

/// <summary>Request body for creating or updating a set.</summary>
public class SaveCookieCutterSetDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string? Comments { get; set; }
}
