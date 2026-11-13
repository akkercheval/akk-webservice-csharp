using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AkkWebService.Models;

[Table("CookieCutters")]
public class CookieCutter
{
    [Key]
    public long CookieCutterId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Column(TypeName = "decimal(6,2)")]
    public decimal? LengthInches { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? WidthInches { get; set; }

    /// <summary>Longer of length/width. Computed by the database; read-only.</summary>
    [Column(TypeName = "decimal(6,2)")]
    public decimal? MaxDimensionInches { get; private set; }

    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;

    [MaxLength(100)]
    public string? Brand { get; set; }

    [MaxLength(25)]
    public string? Color { get; set; }

    /// <summary>True if the cutter also presses a design into the top of the cookie.</summary>
    public bool HasImprint { get; set; }

    public int? ToteId { get; set; }
    public Tote? Tote { get; set; }

    public int? SetId { get; set; }
    public CookieCutterSet? Set { get; set; }

    /// <summary>Position within the set (for example, largest = 1).</summary>
    public int? SetSortOrder { get; set; }

    public string? Comments { get; set; }

    public DateOnly? DateAcquired { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(100)]
    public string? CreatedBy { get; set; }

    [MaxLength(100)]
    public string? UpdatedBy { get; set; }

    public List<CookieCutterTag> CookieCutterTags { get; set; } = new();
}
