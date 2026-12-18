using System.Globalization;
using MauiDesigner.Core.Document;
using MauiDesigner.Core.Layout;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Interaction;

/// <summary>Interactive design surface: layout, hit testing, move, resize, and snapping.</summary>
public sealed class DesignSurface
{
    private readonly DesignerDocument _document;
    private readonly LayoutEngine _engine = new();

    public DesignSurface(DesignerDocument document)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
    }

    public double ViewportWidth { get; set; } = 390;

    public double ViewportHeight { get; set; } = 844;

    public LayoutResult Layout() => _engine.Layout(_document.Document, ViewportWidth, ViewportHeight);

    public XamlElement? SelectAt(double x, double y)
    {
        XamlElement? hit = Layout().HitTest(x, y);
        if (hit is not null)
        {
            _document.Select(hit);
        }

        return hit;
    }

    public bool MoveSelected(double dx, double dy, double snapThreshold = 4)
    {
        XamlElement? element = _document.Selected;
        if (element is null || ReferenceEquals(element, _document.Document.Root) || element.Parent is null)
        {
            return false;
        }

        LayoutResult layout = Layout();
        DesignRect bounds = layout.GetBounds(element);
        (double snappedDx, double snappedDy) = Snap(layout, element, bounds, dx, dy, snapThreshold);

        if (element.Parent.LocalName == "AbsoluteLayout")
        {
            string current = element.GetAttribute("AbsoluteLayout.LayoutBounds") ?? element.GetAttribute("LayoutBounds") ?? "0,0,Auto,Auto";
            string[] parts = current.Split(',', StringSplitOptions.TrimEntries);
            double x = Parse(parts, 0, 0) + snappedDx;
            double y = Parse(parts, 1, 0) + snappedDy;
            string width = parts.Length > 2 ? parts[2] : "Auto";
            string height = parts.Length > 3 ? parts[3] : "Auto";
            return _document.SetProperty(
                element,
                "AbsoluteLayout.LayoutBounds",
                string.Create(CultureInfo.InvariantCulture, $"{x:0.##},{y:0.##},{width},{height}"));
        }

        Thickness margin = Thickness.Parse(element.GetAttribute("Margin"));
        double left = margin.Left + snappedDx;
        double top = margin.Top + snappedDy;
        string value = string.Create(CultureInfo.InvariantCulture, $"{left:0.##},{top:0.##},{margin.Right:0.##},{margin.Bottom:0.##}");
        return _document.SetProperty(element, "Margin", value);
    }

    public bool ResizeSelected(double width, double height)
    {
        XamlElement? element = _document.Selected;
        if (element is null || ReferenceEquals(element, _document.Document.Root))
        {
            return false;
        }

        double safeWidth = Math.Max(1, Math.Round(width));
        double safeHeight = Math.Max(1, Math.Round(height));
        return _document.SetProperties(element, new Dictionary<string, string?>
        {
            ["WidthRequest"] = safeWidth.ToString("0.##", CultureInfo.InvariantCulture),
            ["HeightRequest"] = safeHeight.ToString("0.##", CultureInfo.InvariantCulture),
        });
    }

    public IReadOnlyList<SnapLine> GetSnapLines()
    {
        XamlElement? element = _document.Selected;
        if (element is null)
        {
            return [];
        }

        return Layout().GetSnapLines(element);
    }

    private static (double Dx, double Dy) Snap(LayoutResult layout, XamlElement element, DesignRect bounds, double dx, double dy, double threshold)
    {
        if (threshold <= 0)
        {
            return (dx, dy);
        }

        IReadOnlyList<SnapLine> lines = layout.GetSnapLines(element);
        double bestDx = dx;
        double bestDy = dy;
        double bestXDistance = threshold + 1;
        double bestYDistance = threshold + 1;
        double[] xEdges = [bounds.X + dx, bounds.X + bounds.Width / 2 + dx, bounds.Right + dx];
        double[] yEdges = [bounds.Y + dy, bounds.Y + bounds.Height / 2 + dy, bounds.Bottom + dy];

        foreach (SnapLine line in lines)
        {
            if (line.Orientation == SnapOrientation.Vertical)
            {
                foreach (double edge in xEdges)
                {
                    double distance = Math.Abs(line.Position - edge);
                    if (distance <= threshold && distance < bestXDistance)
                    {
                        bestXDistance = distance;
                        bestDx = dx + (line.Position - edge);
                    }
                }
            }
            else
            {
                foreach (double edge in yEdges)
                {
                    double distance = Math.Abs(line.Position - edge);
                    if (distance <= threshold && distance < bestYDistance)
                    {
                        bestYDistance = distance;
                        bestDy = dy + (line.Position - edge);
                    }
                }
            }
        }

        return (bestDx, bestDy);
    }

    private static double Parse(string[] parts, int index, double fallback)
    {
        if (index >= parts.Length)
        {
            return fallback;
        }

        string part = parts[index].Trim();
        if (part.Length == 0 || part.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return fallback;
        }

        return double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : fallback;
    }
}
