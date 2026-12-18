using System.Globalization;

namespace MauiDesigner.Core.Layout;

/// <summary>A MAUI Thickness value (left, top, right, bottom).</summary>
public readonly record struct Thickness(double Left, double Top, double Right, double Bottom)
{
    public static readonly Thickness Zero = new(0, 0, 0, 0);

    public double Horizontal => Left + Right;

    public double Vertical => Top + Bottom;

    public static Thickness Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Zero;
        }

        string[] parts = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        double[] numbers = parts
            .Select(p => double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0)
            .ToArray();

        return numbers.Length switch
        {
            1 => new Thickness(numbers[0], numbers[0], numbers[0], numbers[0]),
            2 => new Thickness(numbers[0], numbers[1], numbers[0], numbers[1]),
            >= 4 => new Thickness(numbers[0], numbers[1], numbers[2], numbers[3]),
            _ => Zero,
        };
    }
}
