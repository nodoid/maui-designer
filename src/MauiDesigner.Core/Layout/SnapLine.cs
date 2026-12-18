namespace MauiDesigner.Core.Layout;

/// <summary>Orientation of a snap line.</summary>
public enum SnapOrientation
{
    Vertical,
    Horizontal,
}

/// <summary>A guide line that a dragged element can snap to.</summary>
public sealed record SnapLine(SnapOrientation Orientation, double Position, string Source);
