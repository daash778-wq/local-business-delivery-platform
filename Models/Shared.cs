using LocalDelivery.Services;

namespace LocalDelivery.Models;

/// <summary>Model of the shared _Table partial: shows a list of rows with readable headers. Columns ending in _id are hidden.</summary>
public class TableModel
{
    public List<Row> Rows { get; }
    public string Empty { get; set; } = "Nothing to show.";
    public string[] Hide { get; set; } = Array.Empty<string>();
    public TableModel(List<Row> rows) { Rows = rows; }
    public List<string> Columns => Rows.Count == 0
        ? new List<string>()
        : Rows[0].Keys.Where(k => !k.EndsWith("_id", StringComparison.OrdinalIgnoreCase) && !Hide.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList();
}

/// <summary>Model of the _DateRange partial.</summary>
public record DateRangeVm(string From, string To);

/// <summary>One bar of a _BarList chart.</summary>
public record BarItem(string Label, decimal Value, string Text);
public record BarListVm(List<BarItem> Items);

/// <summary>One slice of a _Donut chart.</summary>
public record DonutSlice(string Label, int Value);
public class DonutVm
{
    private static readonly string[] Colors = { "#ff5a3c", "#2563eb", "#16a34a", "#f59e0b", "#8b5cf6", "#06b6d4" };
    public List<DonutSlice> Slices { get; }
    public string Center { get; }
    public DonutVm(List<DonutSlice> slices, string? center = null)
    {
        Slices = slices.Where(s => s.Value > 0).ToList();
        Center = center ?? Slices.Sum(s => s.Value).ToString();
    }
    public string Color(int i) => Colors[i % Colors.Length];
    public string Gradient()
    {
        var total = Slices.Sum(s => s.Value);
        if (total == 0) return "var(--soft)";
        double at = 0; var parts = new List<string>();
        for (int i = 0; i < Slices.Count; i++)
        {
            var to = at + Slices[i].Value * 100.0 / total;
            parts.Add($"{Color(i)} {at.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}% {to.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%");
            at = to;
        }
        return string.Join(", ", parts);
    }
}

/// <summary>A small column chart (_Spark): one column per label.</summary>
public record SparkItem(string Label, decimal Value);
public record SparkVm(List<SparkItem> Items);
