namespace AkkWebService.Models;

/// <summary>Join row linking a cookie cutter to a tag.</summary>
public class CookieCutterTag
{
    public long CookieCutterId { get; set; }
    public CookieCutter CookieCutter { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
