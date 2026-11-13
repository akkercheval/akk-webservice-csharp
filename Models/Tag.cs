using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AkkWebService.Models;

[Table("Tags")]
public class Tag
{
    public static readonly string[] Categories = { "Occasion", "Subject", "Style" };

    [Key]
    public int TagId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    /// <summary>One of <see cref="Categories"/>: Occasion, Subject, or Style.</summary>
    [Required]
    [MaxLength(30)]
    public string Category { get; set; } = string.Empty;

    /// <summary>Comma-separated alternate words, for example "Xmas, holiday".</summary>
    [MaxLength(200)]
    public string? Synonyms { get; set; }
}
