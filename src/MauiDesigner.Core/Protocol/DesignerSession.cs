using System.Text.Json;
using System.Text.Json.Serialization;
using MauiDesigner.Core.CodeGen;
using MauiDesigner.Core.Document;
using MauiDesigner.Core.Interaction;
using MauiDesigner.Core.Layout;
using MauiDesigner.Core.Properties;
using MauiDesigner.Core.Toolbox;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Protocol;

/// <summary>
/// The designer session. It owns the document, the design surface, and the
/// element identity map, and handles protocol messages from an IDE host.
/// </summary>
public sealed class DesignerSession
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly Dictionary<XamlElement, string> _ids = [];
    private readonly Dictionary<string, XamlElement> _byId = [];
    private int _nextId = 1;
    private DesignSurface _surface;

    public DesignerSession(DesignerDocument document, double viewportWidth = 390, double viewportHeight = 844)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
        _surface = new DesignSurface(document) { ViewportWidth = viewportWidth, ViewportHeight = viewportHeight };
    }

    public DesignerDocument Document { get; private set; }

    public DesignSurface Surface => _surface;

    public static DesignerSession Open(string path, double viewportWidth = 390, double viewportHeight = 844)
    {
        return new DesignerSession(DesignerDocument.Load(path), viewportWidth, viewportHeight);
    }

    public DesignerResponse Handle(DesignerMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        try
        {
            return message.Id switch
            {
                DesignerMessageId.OpenDocument => OpenDocument(message.Payload),
                DesignerMessageId.SaveDocument => SaveDocument(message.Payload),
                DesignerMessageId.InsertElement => InsertElement(message.Payload),
                DesignerMessageId.RemoveElement => RemoveElement(message.Payload),
                DesignerMessageId.MoveElement => MoveElement(message.Payload),
                DesignerMessageId.SetProperty => SetProperty(message.Payload),
                DesignerMessageId.SelectElement => SelectElement(message.Payload),
                DesignerMessageId.MoveElementBy => MoveElementBy(message.Payload),
                DesignerMessageId.ResizeElement => ResizeElement(message.Payload),
                DesignerMessageId.SetViewport => SetViewport(message.Payload),
                DesignerMessageId.Undo => Undo(),
                DesignerMessageId.Redo => Redo(),
                DesignerMessageId.GetState => DesignerResponse.Ok(Serialize(GetState())),
                DesignerMessageId.GetLayout => DesignerResponse.Ok(Serialize(GetState())),
                DesignerMessageId.GetToolbox => DesignerResponse.Ok(Serialize(GetToolbox())),
                DesignerMessageId.GetProperties => GetProperties(message.Payload),
                DesignerMessageId.HitTest => HitTest(message.Payload),
                DesignerMessageId.GetSnapLines => GetSnapLines(),
                DesignerMessageId.CloseDocument => DesignerResponse.Ok(),
                _ => DesignerResponse.Fail($"Unsupported message: {message.Id}."),
            };
        }
        catch (Exception exception)
        {
            return DesignerResponse.Fail(exception.Message);
        }
    }

    public DesignerState GetState()
    {
        LayoutResult layout = _surface.Layout();
        ElementNode root = BuildNode(Document.Document.Root, layout);
        string? selectedId = Document.Selected is null ? null : GetId(Document.Selected);
        string selectedType = Document.Selected?.LocalName ?? Document.Document.Root.LocalName;
        return new DesignerState(
            Document.FilePath,
            Document.IsDirty,
            Document.CanUndo,
            Document.CanRedo,
            selectedId,
            Document.Document.ToXaml(),
            root,
            GetToolbox(),
            GetPropertiesFor(selectedType),
            _surface.ViewportWidth,
            _surface.ViewportHeight);
    }

    public IReadOnlyList<ToolboxItemDto> GetToolbox()
    {
        return ToolboxCatalog.Items
            .Select(item => new ToolboxItemDto(
                item.TypeName,
                item.DisplayName,
                item.Category,
                item.IsCommon,
                item.Glyph,
                item.AcceptsChildren,
                item.DefaultProperties))
            .ToList();
    }

    public IReadOnlyList<PropertyDto> GetPropertiesFor(string typeName)
    {
        return PropertyCatalog.GetProperties(typeName)
            .Select(descriptor => new PropertyDto(
                descriptor.Name,
                descriptor.Kind.ToString(),
                descriptor.DefaultValue,
                descriptor.Category,
                descriptor.EnumValues))
            .ToList();
    }

    public XamlElement? FindElement(string? elementId)
    {
        if (string.IsNullOrEmpty(elementId))
        {
            return null;
        }

        return _byId.TryGetValue(elementId, out XamlElement? element) ? element : null;
    }

    public string GetId(XamlElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (_ids.TryGetValue(element, out string? id))
        {
            return id;
        }

        id = $"e{_nextId++}";
        _ids[element] = id;
        _byId[id] = element;
        return id;
    }

    private DesignerResponse OpenDocument(string? payload)
    {
        OpenDocumentRequest request = Deserialize<OpenDocumentRequest>(payload);
        DesignerDocument document = DesignerDocument.Load(request.Path);
        Document = document;
        _surface = new DesignSurface(document)
        {
            ViewportWidth = _surface.ViewportWidth,
            ViewportHeight = _surface.ViewportHeight,
        };
        ResetIds();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse SaveDocument(string? payload)
    {
        SaveDocumentRequest? request = string.IsNullOrWhiteSpace(payload) ? null : Deserialize<SaveDocumentRequest>(payload);
        if (!string.IsNullOrWhiteSpace(request?.Path))
        {
            Document.SaveAs(request.Path);
        }
        else
        {
            Document.Save();
        }

        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse InsertElement(string? payload)
    {
        InsertElementRequest request = Deserialize<InsertElementRequest>(payload);
        XamlElement parent = RequireElement(request.ParentId);
        XamlElement element = Document.InsertElement(parent, request.TypeName, request.Index);
        GetId(element);
        if (request.X.HasValue || request.Y.HasValue)
        {
            LayoutResult layout = _surface.Layout();
            DesignRect bounds = layout.GetBounds(element);
            double centerX = request.X ?? bounds.X + bounds.Width / 2;
            double centerY = request.Y ?? bounds.Y + bounds.Height / 2;
            _surface.PlaceSelected(centerX, centerY);
        }

        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse RemoveElement(string? payload)
    {
        RemoveElementRequest request = Deserialize<RemoveElementRequest>(payload);
        XamlElement element = RequireElement(request.ElementId);
        if (!Document.RemoveElement(element))
        {
            return DesignerResponse.Fail("The root element cannot be removed.");
        }

        CodeBehindGenerator.Generate(Document);
        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse MoveElement(string? payload)
    {
        MoveElementRequest request = Deserialize<MoveElementRequest>(payload);
        XamlElement element = RequireElement(request.ElementId);
        XamlElement newParent = RequireElement(request.NewParentId);
        if (!Document.MoveElement(element, newParent, request.Index))
        {
            return DesignerResponse.Fail("The element cannot be moved to that position.");
        }

        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse SetProperty(string? payload)
    {
        SetPropertyRequest request = Deserialize<SetPropertyRequest>(payload);
        XamlElement element = RequireElement(request.ElementId);
        PropertyDescriptor? descriptor = PropertyCatalog.GetProperty(element.LocalName, request.Name);
        if (descriptor is not null)
        {
            string? error = PropertyCatalog.Validate(descriptor, request.Value);
            if (error is not null)
            {
                return DesignerResponse.Fail(error);
            }
        }

        string attributeName = request.Name == "Name" ? "x:Name" : request.Name;
        string? oldValue = element.GetAttribute(attributeName);
        Document.SetProperty(element, request.Name, request.Value);
        CodeBehindGenerator.Sync(Document, attributeName, oldValue, request.Value);
        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse SelectElement(string? payload)
    {
        SelectElementRequest request = Deserialize<SelectElementRequest>(payload);
        XamlElement? element = request.ElementId is null ? null : RequireElement(request.ElementId);
        Document.Select(element);
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse MoveElementBy(string? payload)
    {
        MoveElementByRequest request = Deserialize<MoveElementByRequest>(payload);
        XamlElement element = RequireElement(request.ElementId);
        Document.Select(element);
        _surface.MoveSelected(request.Dx, request.Dy);
        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse ResizeElement(string? payload)
    {
        ResizeElementRequest request = Deserialize<ResizeElementRequest>(payload);
        XamlElement element = RequireElement(request.ElementId);
        Document.Select(element);
        _surface.ResizeSelected(request.Width, request.Height, request.Dx ?? 0, request.Dy ?? 0);
        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse SetViewport(string? payload)
    {
        ViewportRequest request = Deserialize<ViewportRequest>(payload);
        _surface.ViewportWidth = Math.Max(1, request.Width);
        _surface.ViewportHeight = Math.Max(1, request.Height);
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse Undo()
    {
        Document.Undo();
        CodeBehindGenerator.Generate(Document);
        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private DesignerResponse Redo()
    {
        Document.Redo();
        CodeBehindGenerator.Generate(Document);
        SaveAfterChange();
        return DesignerResponse.Ok(Serialize(GetState()));
    }

    private void SaveAfterChange()
    {
        if (!string.IsNullOrWhiteSpace(Document.FilePath))
        {
            Document.Save();
        }
    }

    private DesignerResponse GetProperties(string? payload)
    {
        GetPropertiesRequest? request = string.IsNullOrWhiteSpace(payload) ? null : Deserialize<GetPropertiesRequest>(payload);
        XamlElement? element = request?.ElementId is null ? Document.Selected : RequireElement(request.ElementId);
        string typeName = element?.LocalName ?? Document.Document.Root.LocalName;
        return DesignerResponse.Ok(Serialize(GetPropertiesFor(typeName)));
    }

    private DesignerResponse HitTest(string? payload)
    {
        HitTestRequest request = Deserialize<HitTestRequest>(payload);
        XamlElement? hit = _surface.Layout().HitTest(request.X, request.Y);
        return DesignerResponse.Ok(Serialize(hit is null ? null : GetId(hit)));
    }

    private DesignerResponse GetSnapLines()
    {
        IReadOnlyList<SnapLine> lines = _surface.GetSnapLines();
        List<SnapLineDto> result = lines
            .Select(line => new SnapLineDto(line.Orientation.ToString(), line.Position, line.Source))
            .ToList();
        return DesignerResponse.Ok(Serialize(result));
    }

    private XamlElement RequireElement(string? elementId)
    {
        return FindElement(elementId) ?? throw new KeyNotFoundException($"Unknown element id '{elementId}'.");
    }

    private ElementNode BuildNode(XamlElement element, LayoutResult layout)
    {
        string id = GetId(element);
        Dictionary<string, string> properties = new(StringComparer.Ordinal);
        foreach (XamlAttribute attribute in element.Attributes)
        {
            properties[attribute.QualifiedName] = attribute.Value;
        }

        DesignRect bounds = layout.GetBounds(element);
        List<ElementNode> children = element.Children
            .Where(child => !child.IsPropertyElement)
            .Select(child => BuildNode(child, layout))
            .ToList();
        return new ElementNode(
            id,
            element.LocalName,
            element.Name,
            properties,
            new DesignRectDto(bounds.X, bounds.Y, bounds.Width, bounds.Height),
            children);
    }

    private void ResetIds()
    {
        _ids.Clear();
        _byId.Clear();
        _nextId = 1;
    }

    private static T Deserialize<T>(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("The message payload is empty.");
        }

        return JsonSerializer.Deserialize<T>(payload, _json)
            ?? throw new ArgumentException("The message payload is invalid.");
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, _json);
}
