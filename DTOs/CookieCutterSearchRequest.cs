using Microsoft.AspNetCore.Mvc;

namespace AkkWebService.DTOs;

/// <summary>
/// Query-string filters for GET /api/cookiecutters/search. Every filter is optional and
/// all supplied filters must match (AND).
/// </summary>
public class CookieCutterSearchRequest
{
    /// <summary>Partial match on the cutter name.</summary>
    public string? Name { get; set; }

    /// <summary>
    /// Free-text search across name, brand, color, comments, and tag names/synonyms
    /// (so "Xmas" finds cutters tagged Christmas).
    /// </summary>
    public string? Q { get; set; }

    /// <summary>Tag ids. Repeat the parameter to require several: tagId=1&amp;tagId=2.</summary>
    [FromQuery(Name = "tagId")]
    public List<int>? TagIds { get; set; }

    /// <summary>
    /// Tag names or synonyms, matched exactly. Repeat to require several: tag=Christmas&amp;tag=tree.
    /// </summary>
    [FromQuery(Name = "tag")]
    public List<string>? Tags { get; set; }

    /// <summary>Minimum size, compared with the longer of length and width.</summary>
    public decimal? MinSize { get; set; }

    /// <summary>Maximum size, compared with the longer of length and width.</summary>
    public decimal? MaxSize { get; set; }

    public int? MaterialId { get; set; }
    public string? Color { get; set; }
    public bool? HasImprint { get; set; }
    public int? ToteId { get; set; }
    public int? SetId { get; set; }

    /// <summary>true = only cutters in a duplicate pair, false = only cutters not in one.</summary>
    public bool? HasDuplicates { get; set; }

    /// <summary>1-based page number. Used only when PageSize is supplied.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Page size (1-500). Omit to return every match.</summary>
    public int? PageSize { get; set; }
}
