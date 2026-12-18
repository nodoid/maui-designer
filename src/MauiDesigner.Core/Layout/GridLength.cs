using System.Globalization;

namespace MauiDesigner.Core.Layout;

/// <summary>How a Grid row or column is sized.</summary>
public enum GridLengthUnit
{
    Absolute,
    Star,
    Auto,
}

/// <summary>A MAUI GridLength value.</summary>
public readonly record struct GridLength(double Value, GridLengthUnit Unit)
{
    public static GridLength Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new GridLength(1, GridLengthUnit.Star);
        }

        string trimmed = value.Trim();
        if (trimmed.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return new GridLength(0, GridLengthUnit.Auto);
        }

        if (trimmed.EndsWith('*'))
        {
            string number = trimmed[..^1];
            if (number.Length == 0)
            {
                return new GridLength(1, GridLengthUnit.Star);
            }

            return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double star)
                ? new GridLength(star, GridLengthUnit.Star)
                : new GridLength(1, GridLengthUnit.Star);
        }

        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double absolute)
            ? new GridLength(absolute, GridLengthUnit.Absolute)
            : new GridLength(1, GridLengthUnit.Star);
    }
}
