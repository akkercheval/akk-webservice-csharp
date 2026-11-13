namespace AkkWebService.Models;

/// <summary>
/// A pair of cookie cutters that duplicate each other. Stored once per pair with
/// CookieCutterIdA smaller than CookieCutterIdB (enforced by a database CHECK).
/// Rows are removed by the database when either cutter is deleted.
/// </summary>
public class CookieCutterDuplicate
{
    public long CookieCutterIdA { get; set; }
    public CookieCutter CookieCutterA { get; set; } = null!;

    public long CookieCutterIdB { get; set; }
    public CookieCutter CookieCutterB { get; set; } = null!;
}
