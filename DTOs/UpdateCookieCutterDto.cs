using System.ComponentModel.DataAnnotations;

namespace AkkWebService.DTOs;

public class UpdateCookieCutterDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 9999.99)]
    public decimal? LengthInches { get; set; }

    [Range(0.01, 9999.99)]
    public decimal? WidthInches { get; set; }

    [Required]
    public int MaterialId { get; set; }

    [MaxLength(100)]
    public string? Brand { get; set; }

    [MaxLength(25)]
    public string? Color { get; set; }

    public bool HasImprint { get; set; }

    public int? ToteId { get; set; }

    public int? SetId { get; set; }

    public int? SetSortOrder { get; set; }

    public string? Comments { get; set; }

    public DateOnly? DateAcquired { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>If supplied, replaces the cutter's tags. Omit (null) to leave tags unchanged.</summary>
    public List<int>? TagIds { get; set; }
}
