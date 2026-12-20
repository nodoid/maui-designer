using System.Text.Json;
using System.Text.Json.Serialization;
using MauiDesigner.Core.Document;
using MauiDesigner.Core.Protocol;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

public class DesignerSessionTests
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static string Payload(object value) => JsonSerializer.Serialize(value, _json);

    private static DesignerState State(DesignerResponse response)
    {
        Assert.True(response.Success, response.Error);
        Assert.NotNull(response.Payload);
        return JsonSerializer.Deserialize<DesignerState>(response.Payload!, _json)!;
    }

    private static DesignerSession OpenSession(out string path, out DesignerState state)
    {
        path = TestFiles.WriteXaml(TestFiles.SimplePage);
        DesignerSession session = DesignerSession.Open(path);
        state = session.GetState();
        return session;
    }

    [Fact]
    public void Constructor_Throws_WhenDocumentIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DesignerSession(null!));
    }

    [Fact]
    public void Open_ReadsFileAndGetStateDescribesDocument()
    {
        DesignerSession session = OpenSession(out string path, out DesignerState state);

        Assert.Equal(Path.GetFullPath(path), state.FilePath);
        Assert.False(state.IsDirty);
        Assert.False(state.CanUndo);
        Assert.False(state.CanRedo);
        Assert.Equal("ContentPage", state.Root.TypeName);
        Assert.Equal("e1", state.Root.Id);
        Assert.Equal("e1", state.SelectedId);
        Assert.Equal(390, state.ViewportWidth);
        Assert.Equal(844, state.ViewportHeight);
        Assert.Contains("<ContentPage", state.Xaml);
        Assert.NotEmpty(state.Toolbox);
        Assert.Contains(state.Toolbox, t => t.TypeName == "Label" && t.DisplayName == "Label");
        Assert.Contains(state.Properties, p => p.Name == "Title");
        Assert.Equal("TitleLabel", state.Root.Children[0].Children[0].Name);
        Assert.Equal(2, state.Root.Children[0].Children.Count);
        Assert.True(state.Root.Children[0].Children[0].Bounds.Height > 0);
        Assert.True(state.Root.Children[0].Children[0].Properties.ContainsKey("Text"));

        Assert.Contains(session.GetToolbox(), t => t.TypeName == "Grid");
        Assert.Contains(session.GetPropertiesFor("Label"), p => p.Name == "Text" && p.Kind == "String");
        Assert.NotNull(session.Surface);
    }

    [Fact]
    public void Handle_Throws_WhenMessageIsNull()
    {
        DesignerSession session = new(DesignerDocument.CreateNew());
        Assert.Throws<ArgumentNullException>(() => session.Handle(null!));
    }

    [Fact]
    public void Handle_GetStateGetLayoutGetToolboxAndClose()
    {
        DesignerSession session = OpenSession(out _, out DesignerState initial);

        DesignerState fromGetState = State(session.Handle(new DesignerMessage(DesignerMessageId.GetState)));
        DesignerState fromGetLayout = State(session.Handle(new DesignerMessage(DesignerMessageId.GetLayout)));
        Assert.Equal(initial.Root.Id, fromGetState.Root.Id);
        Assert.Equal(initial.Root.Id, fromGetLayout.Root.Id);

        DesignerResponse toolboxResponse = session.Handle(new DesignerMessage(DesignerMessageId.GetToolbox));
        Assert.True(toolboxResponse.Success);
        List<ToolboxItemDto>? toolbox = JsonSerializer.Deserialize<List<ToolboxItemDto>>(toolboxResponse.Payload!, _json);
        Assert.Contains(toolbox!, t => t.TypeName == "Button" && t.AcceptsChildren == false);

        Assert.True(session.Handle(new DesignerMessage(DesignerMessageId.CloseDocument)).Success);
    }

    [Fact]
    public void Handle_InsertRemoveAndMoveElements()
    {
        DesignerSession session = OpenSession(out string path, out DesignerState initial);
        string stackId = initial.Root.Children[0].Id;

        DesignerState inserted = State(session.Handle(new DesignerMessage(
            DesignerMessageId.InsertElement,
            Payload: Payload(new InsertElementRequest(stackId, "Entry")))));
        ElementNode entry = inserted.Root.Children[0].Children[^1];
        Assert.Equal("Entry", entry.TypeName);
        Assert.Equal(entry.Id, inserted.SelectedId);
        Assert.True(inserted.CanUndo);
        Assert.False(inserted.IsDirty);
        Assert.Contains("Entry", File.ReadAllText(path));

        DesignerState placed = State(session.Handle(new DesignerMessage(
            DesignerMessageId.InsertElement,
            Payload: Payload(new InsertElementRequest(stackId, "Button", X: 120, Y: 240)))));
        ElementNode button = placed.Root.Children[0].Children[^1];
        Assert.Equal("Button", button.TypeName);
        Assert.Equal(120, button.Bounds.X + button.Bounds.Width / 2, 3);
        Assert.Equal(240, button.Bounds.Y + button.Bounds.Height / 2, 3);
        Assert.Contains("TranslationX=\"-75\"", File.ReadAllText(path));
        Assert.Equal("65", button.Properties["TranslationY"]);
        Assert.Contains("TranslationY=\"65\"", File.ReadAllText(path));

        DesignerState placedX = State(session.Handle(new DesignerMessage(
            DesignerMessageId.InsertElement,
            Payload: Payload(new InsertElementRequest(stackId, "Label", X: 50)))));
        ElementNode placedXLabel = placedX.Root.Children[0].Children[^1];
        Assert.Equal(50, placedXLabel.Bounds.X + placedXLabel.Bounds.Width / 2, 3);
        Assert.True(placedXLabel.Properties.ContainsKey("TranslationX"));
        Assert.True(placedXLabel.Properties.ContainsKey("TranslationY"));

        DesignerState placedY = State(session.Handle(new DesignerMessage(
            DesignerMessageId.InsertElement,
            Payload: Payload(new InsertElementRequest(stackId, "Label", Y: 60)))));
        ElementNode placedYLabel = placedY.Root.Children[0].Children[^1];
        Assert.Equal(60, placedYLabel.Bounds.Y + placedYLabel.Bounds.Height / 2, 3);
        Assert.True(placedYLabel.Properties.ContainsKey("TranslationX"));
        Assert.True(placedYLabel.Properties.ContainsKey("TranslationY"));

        State(session.Handle(new DesignerMessage(
            DesignerMessageId.RemoveElement,
            Payload: Payload(new RemoveElementRequest(placedY.Root.Children[0].Children[^1].Id)))));
        State(session.Handle(new DesignerMessage(
            DesignerMessageId.RemoveElement,
            Payload: Payload(new RemoveElementRequest(placedX.Root.Children[0].Children[^1].Id)))));
        State(session.Handle(new DesignerMessage(
            DesignerMessageId.RemoveElement,
            Payload: Payload(new RemoveElementRequest(button.Id)))));

        DesignerState moved = State(session.Handle(new DesignerMessage(
            DesignerMessageId.MoveElement,
            Payload: Payload(new MoveElementRequest(entry.Id, inserted.Root.Id, 0)))));
        Assert.Equal("Entry", moved.Root.Children[0].TypeName);

        DesignerState removed = State(session.Handle(new DesignerMessage(
            DesignerMessageId.RemoveElement,
            Payload: Payload(new RemoveElementRequest(entry.Id)))));
        Assert.Single(removed.Root.Children);
        Assert.Equal("VerticalStackLayout", removed.Root.Children[0].TypeName);

        DesignerResponse removeRoot = session.Handle(new DesignerMessage(
            DesignerMessageId.RemoveElement,
            Payload: Payload(new RemoveElementRequest(removed.Root.Id))));
        Assert.False(removeRoot.Success);
        Assert.Contains("root element", removeRoot.Error);

        DesignerResponse moveRoot = session.Handle(new DesignerMessage(
            DesignerMessageId.MoveElement,
            Payload: Payload(new MoveElementRequest(removed.Root.Id, removed.Root.Id, 0))));
        Assert.False(moveRoot.Success);

        DesignerResponse unknownParent = session.Handle(new DesignerMessage(
            DesignerMessageId.InsertElement,
            Payload: Payload(new InsertElementRequest("nope", "Label"))));
        Assert.False(unknownParent.Success);
        Assert.Contains("Unknown element id", unknownParent.Error);
    }

    [Fact]
    public void Handle_InsertIntoAbsoluteLayoutWithPositionSetsLayoutBounds()
    {
        string xaml = """
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
                <AbsoluteLayout>
                    <Label Text="Start" />
                </AbsoluteLayout>
            </ContentPage>
            """;
        string path = TestFiles.WriteXaml(xaml);
        DesignerSession session = DesignerSession.Open(path);
        DesignerState initial = session.GetState();
        string layoutId = initial.Root.Children[0].Id;

        DesignerState placed = State(session.Handle(new DesignerMessage(
            DesignerMessageId.InsertElement,
            Payload: Payload(new InsertElementRequest(layoutId, "Button", X: 100, Y: 150)))));
        ElementNode button = placed.Root.Children[0].Children[^1];

        Assert.Equal("56,130,Auto,Auto", button.Properties["AbsoluteLayout.LayoutBounds"]);
        Assert.Equal(100, button.Bounds.X + button.Bounds.Width / 2, 3);
        Assert.Equal(150, button.Bounds.Y + button.Bounds.Height / 2, 3);
        Assert.Contains("AbsoluteLayout.LayoutBounds=\"56,130,Auto,Auto\"", File.ReadAllText(path));
    }

    [Fact]
    public void Handle_SetPropertyValidatesAndReportsErrors()
    {
        DesignerSession session = OpenSession(out _, out DesignerState initial);
        string labelId = initial.Root.Children[0].Children[0].Id;

        DesignerState updated = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(labelId, "Text", "Changed")))));
        Assert.Equal("Changed", updated.Root.Children[0].Children[0].Properties["Text"]);
        Assert.False(updated.IsDirty);
        Assert.Contains("Changed", File.ReadAllText(updated.FilePath!));

        DesignerResponse invalid = session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(labelId, "WidthRequest", "abc"))));
        Assert.False(invalid.Success);
        Assert.Contains("is not a number", invalid.Error);

        DesignerState custom = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(labelId, "CustomProperty", "Value")))));
        Assert.Equal("Value", custom.Root.Children[0].Children[0].Properties["CustomProperty"]);

        DesignerState cleared = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(labelId, "CustomProperty", null)))));
        Assert.DoesNotContain("CustomProperty", cleared.Root.Children[0].Children[0].Properties.Keys);

        DesignerResponse unknown = session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest("nope", "Text", "x"))));
        Assert.False(unknown.Success);
    }

    [Fact]
    public void Handle_SelectMoveByResizeAndViewport()
    {
        DesignerSession session = OpenSession(out _, out DesignerState initial);
        string labelId = initial.Root.Children[0].Children[0].Id;

        DesignerState selected = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SelectElement,
            Payload: Payload(new SelectElementRequest(labelId)))));
        Assert.Equal(labelId, selected.SelectedId);
        Assert.Contains(selected.Properties, p => p.Name == "Text");

        DesignerState deselected = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SelectElement,
            Payload: Payload(new SelectElementRequest(null)))));
        Assert.Null(deselected.SelectedId);
        Assert.Contains(deselected.Properties, p => p.Name == "Title");

        DesignerState moved = State(session.Handle(new DesignerMessage(
            DesignerMessageId.MoveElementBy,
            Payload: Payload(new MoveElementByRequest(labelId, 10, 15)))));
        Assert.Equal("10", moved.Root.Children[0].Children[0].Properties["TranslationX"]);
        Assert.Equal("15", moved.Root.Children[0].Children[0].Properties["TranslationY"]);

        DesignerState resized = State(session.Handle(new DesignerMessage(
            DesignerMessageId.ResizeElement,
            Payload: Payload(new ResizeElementRequest(labelId, 111, 22)))));
        Assert.Equal("111", resized.Root.Children[0].Children[0].Properties["WidthRequest"]);
        Assert.Equal("22", resized.Root.Children[0].Children[0].Properties["HeightRequest"]);

        DesignerState viewport = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetViewport,
            Payload: Payload(new ViewportRequest(1280, 800)))));
        Assert.Equal(1280, viewport.ViewportWidth);
        Assert.Equal(800, viewport.ViewportHeight);

        DesignerState clamped = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetViewport,
            Payload: Payload(new ViewportRequest(0, -10)))));
        Assert.Equal(1, clamped.ViewportWidth);
        Assert.Equal(1, clamped.ViewportHeight);
    }

    [Fact]
    public void Handle_UndoRedoAndSaveDocument()
    {
        DesignerSession session = OpenSession(out string path, out DesignerState initial);
        string labelId = initial.Root.Children[0].Children[0].Id;

        State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(labelId, "Text", "Edited")))));
        Assert.Contains("Text=\"Edited\"", session.GetState().Xaml);

        DesignerState undone = State(session.Handle(new DesignerMessage(DesignerMessageId.Undo)));
        Assert.Equal("Hello", undone.Root.Children[0].Children[0].Properties["Text"]);
        DesignerState redone = State(session.Handle(new DesignerMessage(DesignerMessageId.Redo)));
        Assert.Equal("Edited", redone.Root.Children[0].Children[0].Properties["Text"]);

        Assert.True(session.Handle(new DesignerMessage(DesignerMessageId.SaveDocument)).Success);
        Assert.Contains("Text=\"Edited\"", File.ReadAllText(path));
        Assert.False(session.GetState().IsDirty);

        string newPath = Path.Combine(TestFiles.TempDirectory(), "Copy.xaml");
        DesignerState savedAs = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SaveDocument,
            Payload: Payload(new SaveDocumentRequest(newPath)))));
        Assert.Equal(Path.GetFullPath(newPath), savedAs.FilePath);
        Assert.True(File.Exists(newPath));

        State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(labelId, "Text", "Again")))));
        Assert.True(session.Handle(new DesignerMessage(
            DesignerMessageId.SaveDocument,
            Payload: Payload(new SaveDocumentRequest(null)))).Success);
        Assert.Contains("Again", File.ReadAllText(newPath));
    }

    [Fact]
    public void Handle_SetPropertyOnUntitledDocument_DoesNotSave()
    {
        DesignerSession session = new(DesignerDocument.CreateNew());
        DesignerState initial = session.GetState();

        DesignerState updated = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SetProperty,
            Payload: Payload(new SetPropertyRequest(initial.Root.Id, "Title", "Unsaved")))));

        Assert.Equal("Unsaved", updated.Root.Properties["Title"]);
        Assert.True(updated.IsDirty);
        Assert.Null(updated.FilePath);
    }

    [Fact]
    public void Handle_GetPropertiesHitTestAndSnapLines()
    {
        DesignerSession session = OpenSession(out _, out DesignerState initial);
        string labelId = initial.Root.Children[0].Children[0].Id;

        DesignerResponse selectedProperties = session.Handle(new DesignerMessage(DesignerMessageId.GetProperties));
        Assert.True(selectedProperties.Success);
        Assert.Contains("Title", selectedProperties.Payload!);

        DesignerResponse elementProperties = session.Handle(new DesignerMessage(
            DesignerMessageId.GetProperties,
            Payload: Payload(new GetPropertiesRequest(labelId))));
        Assert.True(elementProperties.Success);
        Assert.Contains("Text", elementProperties.Payload!);

        DesignerResponse nullElementProperties = session.Handle(new DesignerMessage(
            DesignerMessageId.GetProperties,
            Payload: Payload(new GetPropertiesRequest(null))));
        Assert.True(nullElementProperties.Success);
        Assert.Contains("Title", nullElementProperties.Payload!);

        DesignerResponse unknownProperties = session.Handle(new DesignerMessage(
            DesignerMessageId.GetProperties,
            Payload: Payload(new GetPropertiesRequest("nope"))));
        Assert.False(unknownProperties.Success);

        DesignerResponse hit = session.Handle(new DesignerMessage(
            DesignerMessageId.HitTest,
            Payload: Payload(new HitTestRequest(25, 25))));
        Assert.True(hit.Success);
        Assert.Equal(labelId, JsonSerializer.Deserialize<string>(hit.Payload!, _json));

        DesignerResponse miss = session.Handle(new DesignerMessage(
            DesignerMessageId.HitTest,
            Payload: Payload(new HitTestRequest(5000, 5000))));
        Assert.True(miss.Success);
        Assert.Equal("null", miss.Payload);

        DesignerState selected = State(session.Handle(new DesignerMessage(
            DesignerMessageId.SelectElement,
            Payload: Payload(new SelectElementRequest(labelId)))));
        Assert.Equal(labelId, selected.SelectedId);
        DesignerResponse snap = session.Handle(new DesignerMessage(DesignerMessageId.GetSnapLines));
        Assert.True(snap.Success);
        List<SnapLineDto> lines = JsonSerializer.Deserialize<List<SnapLineDto>>(snap.Payload!, _json)!;
        Assert.NotEmpty(lines);
        Assert.Contains(lines, l => l.Orientation == "Vertical");
        Assert.Contains(lines, l => l.Orientation == "Horizontal");
    }

    [Fact]
    public void Handle_OpenDocumentReplacesSessionAndResetsIds()
    {
        DesignerSession session = OpenSession(out _, out _);
        string second = TestFiles.WriteXaml("<ContentPage xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\"><Label Text=\"Second\" /></ContentPage>", "Second.xaml");

        DesignerState opened = State(session.Handle(new DesignerMessage(
            DesignerMessageId.OpenDocument,
            Payload: Payload(new OpenDocumentRequest(second)))));
        Assert.Equal(Path.GetFullPath(second), opened.FilePath);
        Assert.Equal("e1", opened.Root.Id);
        Assert.Equal("Label", opened.Root.Children[0].TypeName);
        Assert.False(opened.CanUndo);

        DesignerResponse missing = session.Handle(new DesignerMessage(
            DesignerMessageId.OpenDocument,
            Payload: Payload(new OpenDocumentRequest(Path.Combine(TestFiles.TempDirectory(), "missing.xaml")))));
        Assert.False(missing.Success);

        DesignerResponse empty = session.Handle(new DesignerMessage(DesignerMessageId.OpenDocument));
        Assert.False(empty.Success);
        Assert.Contains("payload is empty", empty.Error);
    }

    [Fact]
    public void Handle_ReportsUnsupportedMessagesAndBadPayloads()
    {
        DesignerSession session = OpenSession(out _, out _);

        DesignerResponse unsupported = session.Handle(new DesignerMessage((DesignerMessageId)9999));
        Assert.False(unsupported.Success);
        Assert.Contains("Unsupported message", unsupported.Error);

        DesignerResponse badJson = session.Handle(new DesignerMessage(DesignerMessageId.SelectElement, Payload: "{not json"));
        Assert.False(badJson.Success);

        DesignerResponse nullPayload = session.Handle(new DesignerMessage(DesignerMessageId.SelectElement, Payload: "null"));
        Assert.False(nullPayload.Success);
        Assert.Contains("payload is invalid", nullPayload.Error);
    }

    [Fact]
    public void FindElementAndGetId_HandleLookups()
    {
        DesignerSession session = OpenSession(out _, out DesignerState state);
        XamlElement root = session.Document.Document.Root;

        Assert.Null(session.FindElement(null));
        Assert.Null(session.FindElement(string.Empty));
        Assert.Null(session.FindElement("missing"));
        Assert.Same(root, session.FindElement(state.Root.Id));
        Assert.Equal(state.Root.Id, session.GetId(root));
        Assert.Equal("e2", session.GetId(root.Children[0]));
        Assert.Throws<ArgumentNullException>(() => session.GetId(null!));
    }
}
