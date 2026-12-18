namespace MauiDesigner.Core.Layout;

/// <summary>A rectangle in design-surface coordinates.</summary>
public readonly record struct DesignRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool Contains(double x, double y) => x >= X && x <= Right && y >= Y && y <= Bottom;

    public DesignRect Deflate(double left, double top, double right, double bottom)
    {
        return new DesignRect(
            X + left,
            Y + top,
            Math.Max(0, Width - left - right),
            Math.Max(0, Height - top - bottom));
    }

    public DesignRect Deflate(Thickness thickness)
    {
        return Deflate(thickness.Left, thickness.Top, thickness.Right, thickness.Bottom);
    }
}
