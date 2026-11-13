using System.ComponentModel.DataAnnotations;

namespace AkkWebService.DTOs;

public class MaterialDto
{
    public int MaterialId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CutterCount { get; set; }
}

/// <summary>Request body for creating or updating a material.</summary>
public class SaveMaterialDto
{
    [Required]
    [MaxLength(30)]
    public string Name { get; set; } = string.Empty;
}
