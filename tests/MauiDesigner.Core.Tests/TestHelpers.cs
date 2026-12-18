namespace MauiDesigner.Core.Tests;

internal static class TestFiles
{
    public const string SimplePage = """
        <?xml version="1.0" encoding="utf-8" ?>
        <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
                     xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
                     x:Class="MauiDesignerApp.MainPage">
            <VerticalStackLayout Padding="20" Spacing="10">
                <Label x:Name="TitleLabel" Text="Hello" />
                <Button x:Name="GoButton" Text="Go" />
            </VerticalStackLayout>
        </ContentPage>
        """;

    public static string TempDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "maui-designer-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    public static string WriteXaml(string xaml, string fileName = "MainPage.xaml")
    {
        string path = Path.Combine(TempDirectory(), fileName);
        File.WriteAllText(path, xaml);
        return path;
    }
}
