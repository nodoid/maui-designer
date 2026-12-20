namespace MauiDesigner.Core.Protocol;

public sealed record OpenDocumentRequest(string Path);

public sealed record InsertElementRequest(string ParentId, string TypeName, int? Index = null, double? X = null, double? Y = null);

public sealed record RemoveElementRequest(string ElementId);

public sealed record MoveElementRequest(string ElementId, string NewParentId, int Index);

public sealed record SetPropertyRequest(string ElementId, string Name, string? Value);

public sealed record SelectElementRequest(string? ElementId);

public sealed record ResizeElementRequest(string ElementId, double Width, double Height, double? Dx = null, double? Dy = null);

public sealed record MoveElementByRequest(string ElementId, double Dx, double Dy);

public sealed record SaveDocumentRequest(string? Path = null);

public sealed record ViewportRequest(double Width, double Height);

public sealed record HitTestRequest(double X, double Y);

public sealed record GetPropertiesRequest(string? ElementId);

public sealed record DesignRectDto(double X, double Y, double Width, double Height);

public sealed record ElementNode(
    string Id,
    string TypeName,
    string? Name,
    IReadOnlyDictionary<string, string> Properties,
    DesignRectDto Bounds,
    IReadOnlyList<ElementNode> Children);

public sealed record ToolboxItemDto(
    string TypeName,
    string DisplayName,
    string Category,
    bool IsCommon,
    string Glyph,
    bool AcceptsChildren,
    IReadOnlyDictionary<string, string> DefaultProperties);

public sealed record PropertyDto(
    string Name,
    string Kind,
    string DefaultValue,
    string Category,
    IReadOnlyList<string>? EnumValues);

public sealed record SnapLineDto(string Orientation, double Position, string Source);

public sealed record DesignerState(
    string? FilePath,
    bool IsDirty,
    bool CanUndo,
    bool CanRedo,
    string? SelectedId,
    string Xaml,
    ElementNode Root,
    IReadOnlyList<ToolboxItemDto> Toolbox,
    IReadOnlyList<PropertyDto> Properties,
    double ViewportWidth,
    double ViewportHeight);
