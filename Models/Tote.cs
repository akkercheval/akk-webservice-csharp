using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AkkWebService.Models;

[Table("Totes")]
public class Tote
{
    [Key]
    public int ToteId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Label { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Location { get; set; }

    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }
}
