using System.ComponentModel.DataAnnotations;

namespace AkkWebService.DTOs;

/// <summary>Compact view of one cutter in a duplicate pair.</summary>
public class DuplicateCutterDto
{
    public long CookieCutterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? ToteLabel { get; set; }
}

public class DuplicatePairDto
{
    public DuplicateCutterDto First { get; set; } = new();
    public DuplicateCutterDto Second { get; set; } = new();
}

/// <summary>Request body for marking two cutters as duplicates. Order does not matter.</summary>
public class CreateDuplicateDto
{
    [Required]
    public long CookieCutterIdA { get; set; }

    [Required]
    public long CookieCutterIdB { get; set; }
}
