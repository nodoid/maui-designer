namespace MauiDesigner.Core.Toolbox;

/// <summary>Describes a .NET MAUI control that can be placed on the design surface.</summary>
public sealed class ToolboxItem
{
    public ToolboxItem(
        string typeName,
        string displayName,
        string category,
        bool isCommon,
        string glyph,
        bool acceptsChildren,
        double defaultWidth,
        double defaultHeight,
        IReadOnlyDictionary<string, string>? defaultProperties = null)
    {
        TypeName = typeName ?? throw new ArgumentNullException(nameof(typeName));
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        Category = category ?? throw new ArgumentNullException(nameof(category));
        IsCommon = isCommon;
        Glyph = glyph ?? string.Empty;
        AcceptsChildren = acceptsChildren;
        DefaultWidth = defaultWidth;
        DefaultHeight = defaultHeight;
        DefaultProperties = defaultProperties ?? new Dictionary<string, string>();
    }

    public string TypeName { get; }

    public string DisplayName { get; }

    public string Category { get; }

    public bool IsCommon { get; }

    public string Glyph { get; }

    public bool AcceptsChildren { get; }

    public double DefaultWidth { get; }

    public double DefaultHeight { get; }

    public IReadOnlyDictionary<string, string> DefaultProperties { get; }
}
