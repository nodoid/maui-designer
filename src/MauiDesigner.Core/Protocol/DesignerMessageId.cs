namespace MauiDesigner.Core.Protocol;

/// <summary>
/// Designer protocol message identifiers.
/// Shared values are kept aligned with the WinUI designer protocol that this
/// designer is based on. MAUI-specific messages use the 600+ range.
/// </summary>
public enum DesignerMessageId
{
    VisualTreeMutations = 9,
    ExecuteXamlActions = 507,
    CreateSurface = 516,
    CloseDocument = 517,
    GetProperties = 522,
    HitTest = 526,
    GetSnapLines = 532,
    GetDocumentBuildingActions = 534,

    OpenDocument = 600,
    SaveDocument = 601,
    InsertElement = 602,
    RemoveElement = 603,
    MoveElement = 604,
    SetProperty = 605,
    Undo = 606,
    Redo = 607,
    GetToolbox = 608,
    GetLayout = 609,
    GetState = 610,
    SelectElement = 611,
    MoveElementBy = 612,
    ResizeElement = 613,
    SetViewport = 614,
}

/// <summary>A request sent to the designer session.</summary>
public sealed record DesignerMessage(DesignerMessageId Id, string? RequestId = null, string? Payload = null);

/// <summary>The reply from the designer session.</summary>
public sealed record DesignerResponse(bool Success, string? Payload = null, string? Error = null)
{
    public static DesignerResponse Ok(string? payload = null) => new(true, payload);

    public static DesignerResponse Fail(string error) => new(false, Error: error);
}
