using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MauiDesigner.Core.Protocol;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MauiDesigner.Core.Tests;

public class ServerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly WebApplicationFactory<Program> _factory;

    public ServerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static async Task<DesignerResponse> PostAsync(HttpClient client, string url, object? body = null)
    {
        HttpResponseMessage response = await client.PostAsync(url, JsonContent.Create(body ?? new { }, options: _json));
        string text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {(int)response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<DesignerResponse>(text, _json)!;
    }

    private static async Task<DesignerResponse> GetAsync(HttpClient client, string url)
    {
        HttpResponseMessage response = await client.GetAsync(url);
        string text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} returned {(int)response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<DesignerResponse>(text, _json)!;
    }

    private static DesignerState State(DesignerResponse response)
    {
        Assert.True(response.Success, response.Error);
        Assert.NotNull(response.Payload);
        return JsonSerializer.Deserialize<DesignerState>(response.Payload!, _json)!;
    }

    [Fact]
    public async Task FreshServer_ReportsHealthAndRejectsRequestsWithoutDocument()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage health = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        string healthText = await health.Content.ReadAsStringAsync();
        using (JsonDocument document = JsonDocument.Parse(healthText))
        {
            Assert.Equal("ok", document.RootElement.GetProperty("status").GetString());
            Assert.False(document.RootElement.GetProperty("hasDocument").GetBoolean());
        }

        HttpResponseMessage state = await client.GetAsync("/api/state");
        Assert.Equal(HttpStatusCode.BadRequest, state.StatusCode);
        DesignerResponse stateResponse = JsonSerializer.Deserialize<DesignerResponse>(await state.Content.ReadAsStringAsync(), _json)!;
        Assert.False(stateResponse.Success);
        Assert.Contains("No document", stateResponse.Error);

        HttpResponseMessage undo = await client.PostAsync("/api/undo", JsonContent.Create(new { }));
        Assert.Equal(HttpStatusCode.BadRequest, undo.StatusCode);
        DesignerResponse undoResponse = JsonSerializer.Deserialize<DesignerResponse>(await undo.Content.ReadAsStringAsync(), _json)!;
        Assert.False(undoResponse.Success);

        HttpResponseMessage message = await client.PostAsync(
            "/api/message",
            JsonContent.Create(new DesignerMessage(DesignerMessageId.SelectElement), options: _json));
        Assert.Equal(HttpStatusCode.BadRequest, message.StatusCode);
        DesignerResponse messageResponse = JsonSerializer.Deserialize<DesignerResponse>(await message.Content.ReadAsStringAsync(), _json)!;
        Assert.False(messageResponse.Success);

        HttpResponseMessage toolbox = await client.GetAsync("/api/toolbox");
        Assert.Equal(HttpStatusCode.OK, toolbox.StatusCode);
        using (JsonDocument toolboxJson = JsonDocument.Parse(await toolbox.Content.ReadAsStringAsync()))
        {
            Assert.Equal(0, toolboxJson.RootElement.GetProperty("toolbox").GetArrayLength());
        }

        DesignerState opened = State(await PostAsync(client, "/api/open", new OpenDocumentRequest(TestFiles.WriteXaml(TestFiles.SimplePage))));
        Assert.Equal("ContentPage", opened.Root.TypeName);
    }

    [Fact]
    public async Task Endpoints_EditSaveAndInspectDocument()
    {
        HttpClient client = _factory.CreateClient();
        string path = TestFiles.WriteXaml(TestFiles.SimplePage);

        DesignerState opened = State(await PostAsync(client, "/api/open", new OpenDocumentRequest(path)));
        string rootId = opened.Root.Id;
        string stackId = opened.Root.Children[0].Id;
        string labelId = opened.Root.Children[0].Children[0].Id;

        HttpResponseMessage health = await client.GetAsync("/api/health");
        using (JsonDocument healthJson = JsonDocument.Parse(await health.Content.ReadAsStringAsync()))
        {
            Assert.True(healthJson.RootElement.GetProperty("hasDocument").GetBoolean());
        }

        DesignerState fetched = State(await GetAsync(client, "/api/state"));
        Assert.Equal(opened.Root.Id, fetched.Root.Id);

        HttpResponseMessage toolbox = await client.GetAsync("/api/toolbox");
        using (JsonDocument toolboxJson = JsonDocument.Parse(await toolbox.Content.ReadAsStringAsync()))
        {
            Assert.True(toolboxJson.RootElement.GetProperty("toolbox").GetArrayLength() > 10);
        }

        DesignerState selected = State(await PostAsync(client, "/api/select", new SelectElementRequest(labelId)));
        Assert.Equal(labelId, selected.SelectedId);

        DesignerState property = State(await PostAsync(client, "/api/property", new SetPropertyRequest(labelId, "Text", "Server")));
        Assert.Equal("Server", property.Root.Children[0].Children[0].Properties["Text"]);

        DesignerState inserted = State(await PostAsync(client, "/api/insert", new InsertElementRequest(stackId, "Entry")));
        ElementNode entry = inserted.Root.Children[0].Children[^1];
        Assert.Equal("Entry", entry.TypeName);

        DesignerState moved = State(await PostAsync(client, "/api/move", new MoveElementRequest(entry.Id, rootId, 0)));
        Assert.Equal("Entry", moved.Root.Children[0].TypeName);

        DesignerState movedBy = State(await PostAsync(client, "/api/moveBy", new MoveElementByRequest(labelId, 10, 5)));
        Assert.Equal("10", movedBy.Root.Children[1].Children[0].Properties["TranslationX"]);
        Assert.Equal("5", movedBy.Root.Children[1].Children[0].Properties["TranslationY"]);

        DesignerState resized = State(await PostAsync(client, "/api/resize", new ResizeElementRequest(labelId, 99, 33)));
        Assert.Equal("99", resized.Root.Children[1].Children[0].Properties["WidthRequest"]);

        DesignerState viewport = State(await PostAsync(client, "/api/viewport", new ViewportRequest(500, 700)));
        Assert.Equal(500, viewport.ViewportWidth);
        Assert.Equal(700, viewport.ViewportHeight);

        DesignerResponse hit = await PostAsync(client, "/api/hitTest", new HitTestRequest(12, 10));
        Assert.True(hit.Success);

        DesignerResponse snap = await GetAsync(client, "/api/snaplines");
        Assert.True(snap.Success);

        DesignerState undone = State(await PostAsync(client, "/api/undo"));
        Assert.True(undone.CanRedo);
        DesignerState redone = State(await PostAsync(client, "/api/redo"));
        Assert.Equal(labelId, redone.SelectedId);

        DesignerState removed = State(await PostAsync(client, "/api/remove", new RemoveElementRequest(entry.Id)));
        Assert.Single(removed.Root.Children);

        string savePath = Path.Combine(TestFiles.TempDirectory(), "Saved.xaml");
        DesignerState saved = State(await PostAsync(client, "/api/save", new SaveDocumentRequest(savePath)));
        Assert.Equal(Path.GetFullPath(savePath), saved.FilePath);
        Assert.Contains("Text=\"Server\"", File.ReadAllText(savePath));

        DesignerState savedInPlace = State(await PostAsync(client, "/api/save", new SaveDocumentRequest(null)));
        Assert.False(savedInPlace.IsDirty);

        DesignerState viaMessage = State(await PostAsync(client, "/api/message", new DesignerMessage(
            DesignerMessageId.SelectElement,
            Payload: JsonSerializer.Serialize(new SelectElementRequest(rootId), _json))));
        Assert.Equal(rootId, viaMessage.SelectedId);

        DesignerState openedViaMessage = State(await PostAsync(client, "/api/message", new DesignerMessage(
            DesignerMessageId.OpenDocument,
            Payload: JsonSerializer.Serialize(new OpenDocumentRequest(path), _json))));
        Assert.Equal(Path.GetFullPath(path), openedViaMessage.FilePath);

        DesignerResponse nullOpen = await PostAsync(client, "/api/message", new DesignerMessage(
            DesignerMessageId.OpenDocument,
            Payload: "null"));
        Assert.False(nullOpen.Success);

        DesignerResponse emptyOpen = await PostAsync(client, "/api/message", new DesignerMessage(DesignerMessageId.OpenDocument));
        Assert.False(emptyOpen.Success);

        DesignerResponse unsupported = await PostAsync(client, "/api/message", new DesignerMessage((DesignerMessageId)12345));
        Assert.False(unsupported.Success);
    }
}
