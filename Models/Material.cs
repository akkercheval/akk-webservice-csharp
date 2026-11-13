using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AkkWebService.Models;

[Table("Materials")]
public class Material
{
    [Key]
    public int MaterialId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Name { get; set; } = string.Empty;
}
