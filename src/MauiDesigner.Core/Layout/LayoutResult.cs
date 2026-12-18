using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Layout;

/// <summary>Computed bounds for every element in a document.</summary>
public sealed class LayoutResult
{
    private readonly Dictionary<XamlElement, DesignRect> _bounds;

    public LayoutResult(Dictionary<XamlElement, DesignRect> bounds, double width, double height)
    {
        _bounds = bounds ?? throw new ArgumentNullException(nameof(bounds));
        Width = width;
        Height = height;
    }

    public double Width { get; }

    public double Height { get; }

    public IReadOnlyDictionary<XamlElement, DesignRect> Bounds => _bounds;

    public bool TryGetBounds(XamlElement element, out DesignRect rect) => _bounds.TryGetValue(element, out rect);

    public DesignRect GetBounds(XamlElement element) => _bounds.TryGetValue(element, out DesignRect rect) ? rect : default;

    public XamlElement? HitTest(double x, double y)
    {
        foreach (XamlElement element in _bounds.Keys)
        {
            if (element.Parent is null && _bounds[element].Contains(x, y))
            {
                return HitTestChildren(element, x, y) ?? element;
            }
        }

        return null;
    }

    public IReadOnlyList<SnapLine> GetSnapLines(XamlElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        List<SnapLine> lines = [];
        XamlElement? parent = element.Parent;
        if (parent is null || !_bounds.TryGetValue(parent, out DesignRect parentRect))
        {
            return lines;
        }

        AddLines(lines, parentRect, parent.LocalName);
        foreach (XamlElement sibling in parent.Children)
        {
            if (ReferenceEquals(sibling, element))
            {
                continue;
            }

            if (_bounds.TryGetValue(sibling, out DesignRect siblingRect))
            {
                AddLines(lines, siblingRect, sibling.Name ?? sibling.LocalName);
            }
        }

        return lines;
    }

    private XamlElement? HitTestChildren(XamlElement element, double x, double y)
    {
        IReadOnlyList<XamlElement> children = element.Children;
        for (int i = children.Count - 1; i >= 0; i--)
        {
            XamlElement child = children[i];
            if (_bounds.TryGetValue(child, out DesignRect rect) && rect.Contains(x, y))
            {
                return HitTestChildren(child, x, y) ?? child;
            }
        }

        return null;
    }

    private static void AddLines(List<SnapLine> lines, DesignRect rect, string source)
    {
        lines.Add(new SnapLine(SnapOrientation.Vertical, rect.X, source));
        lines.Add(new SnapLine(SnapOrientation.Vertical, rect.X + rect.Width / 2, source));
        lines.Add(new SnapLine(SnapOrientation.Vertical, rect.Right, source));
        lines.Add(new SnapLine(SnapOrientation.Horizontal, rect.Y, source));
        lines.Add(new SnapLine(SnapOrientation.Horizontal, rect.Y + rect.Height / 2, source));
        lines.Add(new SnapLine(SnapOrientation.Horizontal, rect.Bottom, source));
    }
}
