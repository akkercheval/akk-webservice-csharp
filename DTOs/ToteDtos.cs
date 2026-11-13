using System.ComponentModel.DataAnnotations;

namespace AkkWebService.DTOs;

public class ToteDto
{
    public int ToteId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Notes { get; set; }
    public string? ImageUrl { get; set; }
    public int CutterCount { get; set; }
}

/// <summary>Request body for creating or updating a tote.</summary>
public class SaveToteDto
{
    [Required]
    [MaxLength(30)]
    public string Label { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Location { get; set; }

    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }
}
