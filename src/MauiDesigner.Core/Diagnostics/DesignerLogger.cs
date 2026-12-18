using System.Globalization;

namespace MauiDesigner.Core.Diagnostics;

/// <summary>Writes designer diagnostics to a log file. Logging never throws.</summary>
public static class DesignerLogger
{
    private static readonly object _gate = new();
    private static bool _verbose;

    public static string LogDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MauiDesigner",
        "Logs");

    public static string LogFilePath => Path.Combine(LogDirectory, "maui-designer.log");

    public static bool IsVerboseEnabled => _verbose;

    public static void ConfigureVerboseLogging(bool enabled) => _verbose = enabled;

    public static void LogInformation(string category, string message) => Write("INFO", category, message, null);

    public static void LogWarning(string category, string message) => Write("WARN", category, message, null);

    public static void LogError(string category, string message, Exception? exception = null) => Write("ERROR", category, message, exception);

    public static void LogTrace(string category, string message)
    {
        if (_verbose)
        {
            Write("TRACE", category, message, null);
        }
    }

    public static string? ReadAll()
    {
        return File.Exists(LogFilePath) ? File.ReadAllText(LogFilePath) : null;
    }

    private static void Write(string level, string category, string message, Exception? exception)
    {
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"{DateTime.UtcNow:O} [{level}] [{category}] {message}");
        if (exception is not null)
        {
            line += Environment.NewLine + exception;
        }

        try
        {
            lock (_gate)
            {
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(LogFilePath, line + Environment.NewLine);
            }
        }
        catch (Exception)
        {
            // Diagnostics must never break the designer.
        }
    }
}
