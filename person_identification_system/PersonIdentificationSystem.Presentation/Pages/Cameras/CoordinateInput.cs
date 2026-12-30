using System.Globalization;

namespace PersonIdentificationSystem.Presentation.Pages.Cameras;

/// <summary>
/// The map fills the coordinates as text with a dot. They are read here with the invariant culture,
/// so a server set to Romanian, where the decimal sign is a comma, does not misread them.
/// </summary>
public static class CoordinateInput
{
    /// <summary>False when the text is not a number. Empty text is a valid "no coordinate".</summary>
    public static bool TryParse(string? text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;
            return true;
        }

        return false;
    }

    public static string? Format(double? value) => value?.ToString("0.000000", CultureInfo.InvariantCulture);
}
