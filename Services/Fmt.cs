using System.Globalization;

namespace LocalDelivery.Services;

public static class Fmt
{
    public static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture) + " EGP";
    public static string Cell(object? v) => v switch
    {
        null => "—",
        bool b => b ? "Yes" : "No",
        DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("yyyy-MM-dd") : d.ToString("yyyy-MM-dd HH:mm"),
        TimeSpan t => t.ToString(@"hh\:mm"),
        decimal m => m.ToString("N2", CultureInfo.InvariantCulture),
        _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? ""
    };
    public static string Head(string col)
    {
        var s = col.Replace('_', ' ');
        return s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..];
    }
    public static string Stars(decimal? avg) => avg == null ? "No ratings yet" : $"★ {avg:0.0}";
    /// <summary>Picks a drawn food picture (pizza, bowl, grill, roll, cake, pill) from a product name, category or business type.</summary>
    public static string FoodKind(string name, string type = "")
    {
        var s = (name + " " + type).ToLowerInvariant();
        if (s.Contains("pharmacy") || s.Contains("tablet") || s.Contains("vitamin") || s.Contains("panadol") || s.Contains("aspirin") || s.Contains("sanitizer") || s.Contains("mask") || s.Contains("painkiller") || s.Contains("hygiene")) return "pill";
        if (s.Contains("pizza") || s.Contains("margherita") || s.Contains("pepperoni")) return "pizza";
        if (s.Contains("tiramisu") || s.Contains("ice cream") || s.Contains("konafa") || s.Contains("basbousa") || s.Contains("pudding") || s.Contains("dessert") || s.Contains("sweet")) return "cake";
        if (s.Contains("salmon") || s.Contains("roll") || s.Contains("sushi") || s.Contains("miso")) return "roll";
        if (s.Contains("grill") || s.Contains("kofta") || s.Contains("hawawshi") || s.Contains("sandwich")) return "grill";
        return "bowl";
    }
    public static string Badge(string status) => status.ToLower().Replace(' ', '-');
}
