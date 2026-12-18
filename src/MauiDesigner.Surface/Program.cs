using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using MauiDesigner.Core.Diagnostics;
using MauiDesigner.Core.Protocol;

WebApplicationOptions options = new()
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
};

WebApplicationBuilder builder = WebApplication.CreateBuilder(options);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(json =>
{
    json.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    json.SerializerOptions.PropertyNameCaseInsensitive = true;
    json.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

WebApplication app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

SessionHolder holder = new();
string? startFile = GetArg(args, "--file");
if (!string.IsNullOrWhiteSpace(startFile) && File.Exists(startFile))
{
    holder.Attach(DesignerSession.Open(startFile));
    DesignerLogger.LogInformation("Surface", $"Opened {startFile}");
}

app.MapGet("/api/health", () => Results.Json(new { status = "ok", hasDocument = holder.Session is not null }));
app.MapGet("/api/state", () => holder.Session is null
    ? Results.BadRequest(DesignerResponse.Fail("No document is open."))
    : Results.Json(DesignerResponse.Ok(Serialize(holder.Session.GetState())), JsonOptions));
app.MapGet("/api/toolbox", () =>
{
    IReadOnlyList<ToolboxItemDto> toolbox = holder.Session?.GetToolbox() ?? [];
    return Results.Json(new { toolbox }, JsonOptions);
});
app.MapGet("/api/image", (string? source) =>
{
    string? xamlPath = holder.Session?.Document.FilePath;
    if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(xamlPath))
    {
        return Results.NotFound();
    }

    string? imagePath = ResolveImagePath(xamlPath, source);
    if (imagePath is null)
    {
        return Results.NotFound();
    }

    return Results.File(imagePath, GetImageContentType(imagePath));
});
app.MapGet("/api/snaplines", () => Dispatch(holder, DesignerMessageId.GetSnapLines));

app.MapPost("/api/open", (OpenDocumentRequest request) => Dispatch(holder, DesignerMessageId.OpenDocument, request));
app.MapPost("/api/save", (SaveDocumentRequest? request) => Dispatch(holder, DesignerMessageId.SaveDocument, request ?? new SaveDocumentRequest()));
app.MapPost("/api/select", (SelectElementRequest request) => Dispatch(holder, DesignerMessageId.SelectElement, request));
app.MapPost("/api/insert", (InsertElementRequest request) => Dispatch(holder, DesignerMessageId.InsertElement, request));
app.MapPost("/api/remove", (RemoveElementRequest request) => Dispatch(holder, DesignerMessageId.RemoveElement, request));
app.MapPost("/api/move", (MoveElementRequest request) => Dispatch(holder, DesignerMessageId.MoveElement, request));
app.MapPost("/api/moveBy", (MoveElementByRequest request) => Dispatch(holder, DesignerMessageId.MoveElementBy, request));
app.MapPost("/api/resize", (ResizeElementRequest request) => Dispatch(holder, DesignerMessageId.ResizeElement, request));
app.MapPost("/api/property", (SetPropertyRequest request) => Dispatch(holder, DesignerMessageId.SetProperty, request));
app.MapPost("/api/viewport", (ViewportRequest request) => Dispatch(holder, DesignerMessageId.SetViewport, request));
app.MapPost("/api/hitTest", (HitTestRequest request) => Dispatch(holder, DesignerMessageId.HitTest, request));
app.MapPost("/api/undo", () => Dispatch(holder, DesignerMessageId.Undo));
app.MapPost("/api/redo", () => Dispatch(holder, DesignerMessageId.Redo));
app.MapPost("/api/message", (DesignerMessage message) =>
{
    if (holder.Session is null)
    {
        return Results.BadRequest(DesignerResponse.Fail("No document is open."));
    }

    holder.AttachIfOpened(message);
    DesignerResponse response = holder.Session.Handle(message);
    return Results.Json(response, JsonOptions);
});

int port = int.TryParse(GetArg(args, "--port"), out int parsedPort) ? parsedPort : 5123;
bool noBrowser = args.Contains("--no-browser");
string url = $"http://127.0.0.1:{port}";
bool isTestHost = !string.Equals(
    Assembly.GetEntryAssembly()?.GetName().Name,
    "MauiDesigner.Surface",
    StringComparison.OrdinalIgnoreCase);

app.Urls.Add(url);
await app.StartAsync();

if (!isTestHost)
{
    Console.WriteLine($"MAUIDESIGNER_URL={url}");
    Console.Out.Flush();
    DesignerLogger.LogInformation("Surface", $"Listening on {url}");

    if (!noBrowser)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            DesignerLogger.LogWarning("Surface", $"Could not open the browser: {exception.Message}");
        }
    }
}

await app.WaitForShutdownAsync();
return 0;

static IResult Dispatch(SessionHolder holder, DesignerMessageId id, object? payload = null)
{
    string? json = payload is null ? null : JsonSerializer.Serialize(payload, JsonOptions);
    DesignerMessage message = new(id, Payload: json);
    holder.AttachIfOpened(message);
    if (holder.Session is null)
    {
        return Results.BadRequest(DesignerResponse.Fail("No document is open."));
    }

    DesignerResponse response = holder.Session.Handle(message);
    return Results.Json(response, JsonOptions);
}

static string? GetArg(string[] arguments, string name)
{
    int index = Array.IndexOf(arguments, name);
    return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
}

static string? ResolveImagePath(string xamlPath, string source)
{
    string trimmed = source.Trim();
    if (trimmed.Length == 0
        || trimmed.StartsWith('{')
        || trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
    {
        return null;
    }

    trimmed = trimmed.Replace('\\', '/');
    string fileName = Path.GetFileName(trimmed);
    if (string.IsNullOrEmpty(fileName) || !IsImageExtension(Path.GetExtension(fileName)))
    {
        return null;
    }

    string? xamlDirectory = Path.GetDirectoryName(xamlPath);
    if (string.IsNullOrEmpty(xamlDirectory))
    {
        return null;
    }

    string projectDirectory = FindProjectDirectory(xamlDirectory) ?? xamlDirectory;
    List<string> candidates =
    [
        Path.Combine(xamlDirectory, trimmed),
        Path.Combine(projectDirectory, trimmed),
        Path.Combine(projectDirectory, "Resources", "Images", trimmed),
        Path.Combine(projectDirectory, "Resources", "Images", fileName),
        Path.Combine(projectDirectory, "Resources", "Raw", fileName),
        Path.Combine(xamlDirectory, "Resources", "Images", fileName),
    ];

    foreach (string candidate in candidates)
    {
        string fullPath = Path.GetFullPath(candidate);
        if (!IsUnderDirectory(fullPath, projectDirectory) && !IsUnderDirectory(fullPath, xamlDirectory))
        {
            continue;
        }

        if (File.Exists(fullPath))
        {
            return fullPath;
        }
    }

    try
    {
        foreach (string file in Directory.EnumerateFiles(projectDirectory, fileName, SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(projectDirectory, file);
            string firstSegment = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
            if (firstSegment is "bin" or "obj" or ".git" or ".vs" or ".idea")
            {
                continue;
            }

            return file;
        }
    }
    catch (Exception)
    {
        // An unreadable project folder is treated as image not found.
    }

    return null;
}

static string? FindProjectDirectory(string startDirectory)
{
    DirectoryInfo? current = new DirectoryInfo(startDirectory);
    while (current is not null)
    {
        if (current.EnumerateFiles("*.csproj").Any())
        {
            return current.FullName;
        }

        current = current.Parent;
    }

    return null;
}

static bool IsUnderDirectory(string path, string directory)
{
    string prefix = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        + Path.DirectorySeparatorChar;
    return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
}

static bool IsImageExtension(string extension)
{
    return extension.ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".svg" or ".webp" or ".ico";
}

static string GetImageContentType(string path)
{
    return Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        ".svg" => "image/svg+xml",
        ".webp" => "image/webp",
        ".ico" => "image/x-icon",
        _ => "application/octet-stream",
    };
}

public partial class Program
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);
}

internal sealed class SessionHolder
{
    public DesignerSession? Session { get; private set; }

    public void Attach(DesignerSession session) => Session = session;

    public void AttachIfOpened(DesignerMessage message)
    {
        if (message.Id != DesignerMessageId.OpenDocument || string.IsNullOrWhiteSpace(message.Payload))
        {
            return;
        }

        OpenDocumentRequest? request = JsonSerializer.Deserialize<OpenDocumentRequest>(message.Payload, Program.JsonOptions);
        if (request is not null && !string.IsNullOrWhiteSpace(request.Path))
        {
            Session = DesignerSession.Open(request.Path);
        }
    }
}
