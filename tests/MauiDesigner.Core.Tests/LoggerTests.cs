using MauiDesigner.Core.Diagnostics;

namespace MauiDesigner.Core.Tests;

public class DesignerLoggerTests
{
    [Fact]
    public void Logger_WritesLevelsAndHonoursVerboseFlag()
    {
        string originalDirectory = DesignerLogger.LogDirectory;
        try
        {
            string directory = TestFiles.TempDirectory();
            DesignerLogger.LogDirectory = directory;
            DesignerLogger.ConfigureVerboseLogging(false);

            Assert.Equal(Path.Combine(directory, "maui-designer.log"), DesignerLogger.LogFilePath);
            Assert.False(DesignerLogger.IsVerboseEnabled);
            Assert.Null(DesignerLogger.ReadAll());

            DesignerLogger.LogTrace("Trace", "hidden");
            Assert.Null(DesignerLogger.ReadAll());

            DesignerLogger.LogInformation("Info", "information message");
            DesignerLogger.LogWarning("Warn", "warning message");
            DesignerLogger.LogError("Error", "error message", new InvalidOperationException("boom"));

            string? content = DesignerLogger.ReadAll();
            Assert.NotNull(content);
            Assert.Contains("[INFO] [Info] information message", content);
            Assert.Contains("[WARN] [Warn] warning message", content);
            Assert.Contains("[ERROR] [Error] error message", content);
            Assert.Contains("boom", content);

            DesignerLogger.ConfigureVerboseLogging(true);
            Assert.True(DesignerLogger.IsVerboseEnabled);
            DesignerLogger.LogTrace("Trace", "visible trace");
            Assert.Contains("[TRACE] [Trace] visible trace", DesignerLogger.ReadAll());
        }
        finally
        {
            DesignerLogger.LogDirectory = originalDirectory;
            DesignerLogger.ConfigureVerboseLogging(false);
        }
    }

    [Fact]
    public void Logger_SwallowsFileSystemErrors()
    {
        string originalDirectory = DesignerLogger.LogDirectory;
        try
        {
            string blockerFile = Path.Combine(TestFiles.TempDirectory(), "blocker");
            File.WriteAllText(blockerFile, "not a directory");
            DesignerLogger.LogDirectory = blockerFile;

            Exception? exception = Record.Exception(() => DesignerLogger.LogInformation("Info", "message"));

            Assert.Null(exception);
        }
        finally
        {
            DesignerLogger.LogDirectory = originalDirectory;
        }
    }
}
