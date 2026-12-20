using MauiDesigner.Core.CodeGen;
using MauiDesigner.Core.Document;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

public class CodeBehindGeneratorTests : IDisposable
{
    private const string ButtonXaml = """
        <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml" x:Class="Test.MainPage">
            <VerticalStackLayout>
                <Button x:Name="CounterBtn" Text="Click me" />
            </VerticalStackLayout>
        </ContentPage>
        """;

    private const string BaseCode = """
        namespace Test;

        public partial class MainPage : ContentPage
        {
            public MainPage()
            {
                InitializeComponent();
            }
        }
        """;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "maui-designer-codegen-" + Guid.NewGuid().ToString("N"));

    public CodeBehindGeneratorTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, true);
        }
        catch (IOException)
        {
            // The temp folder can stay behind.
        }
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  ", null)]
    [InlineData("CounterCommand", "CounterCommand")]
    [InlineData("{Binding CounterCommand}", "CounterCommand")]
    [InlineData("{Binding Path=CounterCommand}", "CounterCommand")]
    [InlineData("{Binding CounterCommand, Mode=OneWay}", "CounterCommand")]
    [InlineData("{Binding CounterCommand Mode=OneWay}", "CounterCommand")]
    [InlineData("{Binding CounterCommand=OneWay}", "CounterCommand")]
    [InlineData("{Binding}", null)]
    [InlineData("{Binding Path=}", null)]
    [InlineData("{Binding 123bad}", null)]
    [InlineData("{StaticResource Foo}", null)]
    [InlineData("{Binding Foo", null)]
    [InlineData("1Bad", null)]
    public void ExtractCommandName_HandlesValues(string? value, string? expected)
    {
        Assert.Equal(expected, CodeBehindGenerator.ExtractCommandName(value));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("{Binding Progress}", "Progress")]
    [InlineData("{Binding Path=Title, Mode=OneWay}", "Title")]
    [InlineData("{Binding Source={x:Reference vm}, Path=Title}", null)]
    [InlineData("{Binding RelativeSource={RelativeSource Self}}", null)]
    [InlineData("{StaticResource Foo}", null)]
    [InlineData("0.5", null)]
    public void ExtractBindingPath_HandlesValues(string? value, string? expected)
    {
        Assert.Equal(expected, CodeBehindGenerator.ExtractBindingPath(value));
    }

    [Fact]
    public void Generate_AddsAndRemovesCodeBehindPropertiesForBindings()
    {
        const string boundXaml = """
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml" x:Class="Test.MainPage">
                <VerticalStackLayout>
                    <ProgressBar Progress="{Binding ProgressValue}" />
                    <CheckBox IsChecked="{Binding IsDone}" />
                    <Label Text="{Binding Title}" TextColor="{Binding TitleColor}" Margin="{Binding LabelMargin}" />
                    <Label Text="{Binding Title}" />
                    <Image Source="{Binding ImageSource}" />
                </VerticalStackLayout>
            </ContentPage>
            """;
        DesignerDocument document = CreateDocument("Bindings", boundXaml, BaseCode);
        Assert.True(CodeBehindGenerator.Generate(document));
        string code = ReadCode(document);
        Assert.Contains("public double ProgressValue { get; set; }", code);
        Assert.Contains("public bool IsDone { get; set; }", code);
        Assert.Contains("public string Title { get; set; } = string.Empty;", code);
        Assert.Contains("public Microsoft.Maui.Graphics.Color TitleColor { get; set; }", code);
        Assert.Contains("public Microsoft.Maui.Thickness LabelMargin { get; set; }", code);
        Assert.Contains("public Microsoft.Maui.Controls.ImageSource ImageSource { get; set; }", code);
        Assert.Equal(1, CountOccurrences(code, "public string Title"));

        XamlElement progress = document.Document.Root.Children[0].Children[0];
        progress.SetAttribute("Progress", "0.5");
        Assert.True(CodeBehindGenerator.Generate(document));
        code = ReadCode(document);
        Assert.DoesNotContain("ProgressValue", code);
        Assert.Contains("public bool IsDone { get; set; }", code);
    }

    [Theory]
    [InlineData(null, "OnClick", null)]
    [InlineData("Clicked", null, null)]
    [InlineData("Clicked", "  ", null)]
    [InlineData("Clicked", " OnClick ", "OnClick")]
    [InlineData("Clicked", "1bad", null)]
    [InlineData("Unknown", "OnClick", null)]
    public void ExtractEventHandlerName_HandlesValues(string? eventName, string? value, string? expected)
    {
        Assert.Equal(expected, CodeBehindGenerator.ExtractEventHandlerName(eventName, value));
    }

    [Fact]
    public void IsEventName_ChecksKnownEvents()
    {
        Assert.False(CodeBehindGenerator.IsEventName(null));
        Assert.True(CodeBehindGenerator.IsEventName("Clicked"));
        Assert.False(CodeBehindGenerator.IsEventName("NotAnEvent"));
    }

    [Fact]
    public void ContainsEventAndCommand_FindNestedAttributes()
    {
        DesignerDocument document = CreateDocument("Contains", ButtonXaml, BaseCode);
        XamlElement button = FindButton(document);
        button.SetAttribute("Clicked", "OnTap");
        button.SetAttribute("Command", "{Binding GoCommand}");

        Assert.True(CodeBehindGenerator.ContainsEvent(document, "OnTap"));
        Assert.False(CodeBehindGenerator.ContainsEvent(document, "Other"));
        Assert.True(CodeBehindGenerator.ContainsCommand(document, "GoCommand"));
        Assert.False(CodeBehindGenerator.ContainsCommand(document, "Other"));

        string propertyElementXaml = """
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui">
                <ContentPage.Content>
                    <VerticalStackLayout />
                </ContentPage.Content>
            </ContentPage>
            """;
        XamlDocument parsed = XamlDocument.Parse(propertyElementXaml);
        Assert.False(CodeBehindGenerator.ContainsEvent(new DesignerDocument(parsed, Path.Combine(_directory, "Props.xaml")), "OnTap"));
    }

    [Fact]
    public void Generate_InsertsAndDeduplicatesMembers()
    {
        DesignerDocument document = CreateDocument("Insert", ButtonXaml, BaseCode);
        XamlElement button = FindButton(document);
        button.SetAttribute("Clicked", "OnClicked");
        button.SetAttribute("Command", "{Binding SaveCommand}");
        button.SetAttribute("CommandParameter", "42");

        Assert.True(CodeBehindGenerator.Generate(document));
        Assert.False(CodeBehindGenerator.Generate(document));

        string code = ReadCode(document);
        Assert.Contains(CodeBehindGenerator.StartMarker, code);
        Assert.Contains(CodeBehindGenerator.EndMarker, code);
        Assert.Contains("private void OnClicked(object? sender, EventArgs e)", code);
        Assert.Contains("public System.Windows.Input.ICommand SaveCommand { get; }", code);
        Assert.Contains("// Handle SaveCommand here.", code);
        Assert.Equal(1, CountOccurrences(code, "private void OnClicked"));
        Assert.Equal(1, CountOccurrences(code, "ICommand SaveCommand"));
        Assert.DoesNotContain("CommandParameter", code);
        Assert.True(code.IndexOf("OnClicked", StringComparison.Ordinal) > code.LastIndexOf("InitializeComponent", StringComparison.Ordinal));
    }

    [Fact]
    public void Generate_ReplacesExistingBlockAndRemovesItWhenCleared()
    {
        DesignerDocument document = CreateDocument("Replace", ButtonXaml, BaseCode);
        XamlElement button = FindButton(document);
        button.SetAttribute("Command", "FirstCommand");
        button.SetAttribute("Clicked", "OnFirst");
        Assert.True(CodeBehindGenerator.Generate(document));

        button.SetAttribute("Command", "SecondCommand");
        button.SetAttribute("Clicked", "OnSecond");
        Assert.True(CodeBehindGenerator.Generate(document));
        string code = ReadCode(document);
        Assert.DoesNotContain("FirstCommand", code);
        Assert.DoesNotContain("OnFirst", code);
        Assert.Contains("SecondCommand", code);
        Assert.Contains("OnSecond", code);
        Assert.Equal(1, CountOccurrences(code, CodeBehindGenerator.StartMarker));

        button.SetAttribute("Command", null);
        button.SetAttribute("Clicked", null);
        Assert.True(CodeBehindGenerator.Generate(document));
        code = ReadCode(document);
        Assert.DoesNotContain(CodeBehindGenerator.StartMarker, code);
        Assert.DoesNotContain("SecondCommand", code);
        Assert.False(CodeBehindGenerator.Generate(document));
    }

    [Fact]
    public void Generate_SkipsMembersThatAlreadyExist()
    {
        string code = BaseCode.Replace(
            "    }",
            "    }\n\n    private void OnExisting(object? sender, EventArgs e)\n    {\n    }\n\n    public ICommand KeepCommand { get; } = new Command(() => { });\n    public ICommand OtherCommand\n    {\n        get;\n    }",
            StringComparison.Ordinal);
        DesignerDocument document = CreateDocument("Existing", ButtonXaml, code);
        XamlElement button = FindButton(document);
        button.SetAttribute("Clicked", "OnExisting");
        button.SetAttribute("Command", "KeepCommand");
        XamlElement label = new("Label");
        label.SetAttribute("Command", "OtherCommand");
        document.Document.Root.Children[0].AddChild(label);

        Assert.False(CodeBehindGenerator.Generate(document));
        Assert.Equal(code, ReadCode(document));
    }

    [Fact]
    public void Generate_ReturnsFalseWithoutCodeBehind()
    {
        DesignerDocument noPath = new(XamlDocument.Parse(ButtonXaml));
        Assert.False(CodeBehindGenerator.Generate(noPath));

        string xamlPath = Path.Combine(_directory, "NoCode.xaml");
        File.WriteAllText(xamlPath, ButtonXaml);
        DesignerDocument missing = DesignerDocument.Load(xamlPath);
        FindButton(missing).SetAttribute("Command", "NoCodeCommand");
        Assert.False(CodeBehindGenerator.Generate(missing));
    }

    [Fact]
    public void Generate_HandlesNonXamlFileNameAndOddFiles()
    {
        string textPath = Path.Combine(_directory, "Page.txt");
        string textCodePath = Path.Combine(_directory, "Page.cs");
        File.WriteAllText(textPath, ButtonXaml);
        File.WriteAllText(textCodePath, BaseCode);
        DesignerDocument textDocument = new(XamlDocument.Parse(ButtonXaml), textPath);
        FindButton(textDocument).SetAttribute("Command", "TextCommand");
        Assert.True(CodeBehindGenerator.Generate(textDocument));
        Assert.Contains("TextCommand", File.ReadAllText(textCodePath));

        string[] oddCodes =
        [
            "// nothing here\n",
            "public partial class MainPage\n",
            "public partial class MainPage {\n",
            "public partial class MainPage {\n    void Foo() {\n    }\n}\n",
            $"public partial class MainPage {{\n    {CodeBehindGenerator.StartMarker}\n}}\n",
        ];
        for (int i = 0; i < oddCodes.Length; i++)
        {
            string name = "Odd" + i;
            DesignerDocument document = CreateDocument(name, ButtonXaml, oddCodes[i]);
            FindButton(document).SetAttribute("Command", "OddCommand");
            bool changed = CodeBehindGenerator.Generate(document);
            if (i >= 3)
            {
                Assert.True(changed);
                Assert.Contains("OddCommand", ReadCode(document));
            }
            else
            {
                Assert.False(changed);
            }
        }

        string blockScoped = "namespace Test {\npublic partial class MainPage {\n    public MainPage() {\n    }\n}\n}\n";
        DesignerDocument scoped = CreateDocument("Scoped", ButtonXaml, blockScoped);
        FindButton(scoped).SetAttribute("Command", "ScopedCommand");
        Assert.True(CodeBehindGenerator.Generate(scoped));
        string scopedCode = ReadCode(scoped);
        Assert.Contains("ScopedCommand", scopedCode);
        Assert.EndsWith("\n}\n", scopedCode, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoveEventHandler_RemovesMethodsAndHandlesBadInput()
    {
        const string code = """
            namespace Test;

            public partial class MainPage : ContentPage
            {
                private void OnClick(object? sender, EventArgs e)
                {
                    if (true)
                    {
                        // logic
                    }
                }

                private void OnBrace(object? sender, EventArgs e)
                {
                }
            }
            """;
        DesignerDocument document = CreateDocument("RemoveEvent", ButtonXaml, code);
        Assert.True(CodeBehindGenerator.RemoveEventHandler(document, "OnClick"));
        string updated = ReadCode(document);
        Assert.DoesNotContain("OnClick", updated);
        Assert.Contains("OnBrace", updated);
        Assert.False(CodeBehindGenerator.RemoveEventHandler(document, "OnClick"));
        Assert.False(CodeBehindGenerator.RemoveEventHandler(document, "Missing"));

        DesignerDocument noBrace = CreateDocument("NoBraceEvent", ButtonXaml, "public partial class MainPage {\n    private void NoBrace();\n}\n");
        Assert.False(CodeBehindGenerator.RemoveEventHandler(noBrace, "NoBrace"));
        DesignerDocument broken = CreateDocument("BrokenEvent", ButtonXaml, "public partial class MainPage {\n    private void Broken()\n    {\n");
        Assert.False(CodeBehindGenerator.RemoveEventHandler(broken, "Broken"));

        DesignerDocument noCode = new(XamlDocument.Parse(ButtonXaml), Path.Combine(_directory, "NoCode.xaml"));
        Assert.False(CodeBehindGenerator.RemoveEventHandler(noCode, "OnClick"));
        Assert.False(CodeBehindGenerator.RemoveEventHandler(new DesignerDocument(XamlDocument.Parse(ButtonXaml)), "OnClick"));
        Assert.ThrowsAny<ArgumentException>(() => CodeBehindGenerator.RemoveEventHandler(document, " "));
    }

    [Fact]
    public void RemoveCommandProperty_RemovesAutoAndInitializedProperties()
    {
        const string code = """
            namespace Test;

            public partial class MainPage : ContentPage
            {
                public ICommand AutoCommand { get; }

                public ICommand? NullableCommand { get; } = null;
                public System.Windows.Input.ICommand GoCommand { get; } = new Microsoft.Maui.Controls.Command((parameter) =>
                {
                    // Handle GoCommand here.
                });
            }
            """;
        DesignerDocument document = CreateDocument("RemoveCommand", ButtonXaml, code);
        Assert.True(CodeBehindGenerator.RemoveCommandProperty(document, "AutoCommand"));
        Assert.True(CodeBehindGenerator.RemoveCommandProperty(document, "NullableCommand"));
        Assert.True(CodeBehindGenerator.RemoveCommandProperty(document, "GoCommand"));
        string updated = ReadCode(document);
        Assert.DoesNotContain("AutoCommand", updated);
        Assert.DoesNotContain("NullableCommand", updated);
        Assert.DoesNotContain("GoCommand", updated);
        Assert.False(CodeBehindGenerator.RemoveCommandProperty(document, "Missing"));
        Assert.False(CodeBehindGenerator.RemoveCommandProperty(new DesignerDocument(XamlDocument.Parse(ButtonXaml)), "AutoCommand"));

        DesignerDocument unclosed = CreateDocument("UnclosedCommand", ButtonXaml, "public partial class MainPage {\n    public ICommand UnclosedCommand {\n");
        Assert.False(CodeBehindGenerator.RemoveCommandProperty(unclosed, "UnclosedCommand"));
    }

    [Fact]
    public void Sync_RemovesOldHandlersAndCommandsWhenNoLongerUsed()
    {
        string code = """
            namespace Test;

            public partial class MainPage : ContentPage
            {
                private void OnOld(object? sender, EventArgs e)
                {
                }

                public System.Windows.Input.ICommand OldCommand { get; } = new Microsoft.Maui.Controls.Command((parameter) =>
                {
                });
            }
            """;
        DesignerDocument document = CreateDocument("Sync", ButtonXaml, code);
        XamlElement button = FindButton(document);
        Assert.True(CodeBehindGenerator.Sync(document, "Clicked", "OnOld", null));
        Assert.DoesNotContain("OnOld", ReadCode(document));
        Assert.True(CodeBehindGenerator.Sync(document, "Command", "{Binding OldCommand}", null));
        Assert.DoesNotContain("OldCommand", ReadCode(document));
        Assert.False(CodeBehindGenerator.Sync(document, "Text", "a", "b"));

        button.SetAttribute("Clicked", "OnNew");
        Assert.True(CodeBehindGenerator.Sync(document, "Clicked", null, "OnNew"));
        Assert.Contains("OnNew", ReadCode(document));

        XamlElement second = new("Label");
        second.SetAttribute("Clicked", "OnShared");
        document.Document.Root.Children[0].AddChild(second);
        Assert.True(CodeBehindGenerator.Sync(document, "Clicked", null, "OnShared"));
        button.SetAttribute("Clicked", "OnOther");
        Assert.True(CodeBehindGenerator.Sync(document, "Clicked", "OnShared", "OnOther"));
        Assert.Contains("OnOther", ReadCode(document));
        Assert.Contains("private void OnShared", ReadCode(document));

        XamlElement sharedCommand = new("Label");
        sharedCommand.SetAttribute("Command", "SharedCommand");
        document.Document.Root.Children[0].AddChild(sharedCommand);
        Assert.True(CodeBehindGenerator.Sync(document, "Command", null, "SharedCommand"));
        button.SetAttribute("Command", "OtherCommand");
        Assert.True(CodeBehindGenerator.Sync(document, "Command", "SharedCommand", "OtherCommand"));
        string finalCode = ReadCode(document);
        Assert.Contains("SharedCommand", finalCode);
        Assert.Contains("OtherCommand", finalCode);
    }

    [Fact]
    public void Sync_HandlesRenamesAndNullDocument()
    {
        DesignerDocument document = CreateDocument("Rename", ButtonXaml, BaseCode);
        XamlElement button = FindButton(document);
        button.SetAttribute("Clicked", "OnRename");
        button.SetAttribute("Command", "RenameCommand");
        Assert.True(CodeBehindGenerator.Sync(document, "Clicked", "OnMissing", "OnRename"));
        string code = ReadCode(document);
        Assert.Contains("OnRename", code);
        Assert.Contains("RenameCommand", code);
        Assert.Throws<ArgumentNullException>(() => CodeBehindGenerator.Sync(null!, "Clicked", null, null));
        Assert.Throws<ArgumentNullException>(() => CodeBehindGenerator.Generate(null!));
        Assert.Throws<ArgumentNullException>(() => CodeBehindGenerator.RemoveEventHandler(null!, "X"));
        Assert.Throws<ArgumentNullException>(() => CodeBehindGenerator.RemoveCommandProperty(null!, "X"));
    }

    private DesignerDocument CreateDocument(string name, string xaml, string codeBehind)
    {
        string folder = Path.Combine(_directory, name);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name + ".xaml");
        File.WriteAllText(path, xaml);
        File.WriteAllText(path + ".cs", codeBehind);
        return DesignerDocument.Load(path);
    }

    private static XamlElement FindButton(DesignerDocument document)
    {
        return document.Document.Root.Children[0].Children[0];
    }

    private static string ReadCode(DesignerDocument document)
    {
        return File.ReadAllText(document.FilePath + ".cs");
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
