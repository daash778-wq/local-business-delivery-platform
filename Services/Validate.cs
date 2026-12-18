using System.Globalization;
using System.Text.RegularExpressions;

namespace LocalDelivery.Services;

/// <summary>Input checks that run BEFORE the database is called. Each returns an error message in the user's words, or null when the value is fine.</summary>
public static class Validate
{
    public static string? Required(string? v, string label) => string.IsNullOrWhiteSpace(v) ? $"{label} is required." : null;
    public static string? Phone(string? v, string label = "Phone", bool required = true)
    {
        if (string.IsNullOrWhiteSpace(v)) return required ? $"{label} is required." : null;
        return Regex.IsMatch(v, @"^\d{11}$") ? null : $"{label} must be exactly 11 digits.";
    }
    public static string? Card(string? v) => v != null && Regex.IsMatch(v, @"^\d{16}$") ? null : "The card number must be exactly 16 digits.";
    public static string? Email(string? v) => v != null && Regex.IsMatch(v, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? null : "Enter a valid email address.";
    public static string? Money(string? v, string label, out decimal n, bool allowZero = false)
    {
        n = 0;
        if (!decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out n)) return $"{label} must be a number.";
        if (n < 0 || (n == 0 && !allowZero)) return allowZero ? $"{label} cannot be negative." : $"{label} must be more than 0.";
        return null;
    }
    public static string? Int(string? v, string label, int min, int max, out int n)
    {
        n = 0;
        if (!int.TryParse(v, out n)) return $"{label} must be a whole number.";
        return n < min || n > max ? $"{label} must be between {min} and {max}." : null;
    }
    public static string? Date(string? v, string label, out DateTime d)
        => DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? null : $"{label} must be a valid date.";
    public static string? Time(string? v, string label, out TimeSpan t)
        => TimeSpan.TryParse(v, CultureInfo.InvariantCulture, out t) ? null : $"{label} must be a valid time.";
    /// <summary>Returns the first non-null message, or null if all are fine.</summary>
    public static string? First(params string?[] msgs) => msgs.FirstOrDefault(m => m != null);
}
