using MauiDesigner.Core.Document;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

public class DesignerDocumentTests
{
    private static DesignerDocument CreateDocument()
    {
        return new DesignerDocument(XamlDocument.Parse(TestFiles.SimplePage));
    }

    [Fact]
    public void Constructor_Throws_WhenDocumentIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DesignerDocument(null!));
    }

    [Fact]
    public void Constructor_SelectsRootAndExposesState()
    {
        XamlDocument xaml = XamlDocument.Parse(TestFiles.SimplePage);
        DesignerDocument document = new(xaml, "/tmp/page.xaml");

        Assert.Same(xaml, document.Document);
        Assert.Same(xaml.Root, document.Selected);
        Assert.Equal("/tmp/page.xaml", document.FilePath);
        Assert.False(document.IsDirty);
        Assert.False(document.CanUndo);
        Assert.False(document.CanRedo);
    }

    [Fact]
    public void Load_ValidatesPathAndReadsFile()
    {
        Assert.Throws<ArgumentException>(() => DesignerDocument.Load(null!));
        Assert.Throws<ArgumentException>(() => DesignerDocument.Load("   "));

        string path = TestFiles.WriteXaml(TestFiles.SimplePage);
        DesignerDocument document = DesignerDocument.Load(path);

        Assert.Equal(Path.GetFullPath(path), document.FilePath);
        Assert.Equal("ContentPage", document.Document.Root.LocalName);
        Assert.NotNull(document.Document.FindByName("TitleLabel"));

        Assert.Throws<FileNotFoundException>(() => DesignerDocument.Load(Path.Combine(TestFiles.TempDirectory(), "missing.xaml")));
    }

    [Fact]
    public void CreateNew_BuildsStarterPage()
    {
        DesignerDocument document = DesignerDocument.CreateNew("HomePage");

        XamlElement root = document.Document.Root;
        Assert.Equal("ContentPage", root.LocalName);
        Assert.Equal("MauiDesignerApp.HomePage", root.GetAttribute("x:Class"));
        Assert.Equal(string.Empty, document.Document.GetPrefix(XamlNamespaces.Maui));
        Assert.Equal("x", document.Document.GetPrefix(XamlNamespaces.Xaml));

        XamlElement layout = root.Children[0];
        Assert.Equal("VerticalStackLayout", layout.LocalName);
        Assert.Equal("20", layout.GetAttribute("Padding"));
        Assert.Equal("Label", layout.Children[0].LocalName);
        Assert.Equal("Hello, .NET MAUI!", layout.Children[0].GetAttribute("Text"));

        DesignerDocument defaultName = DesignerDocument.CreateNew();
        Assert.Equal("MauiDesignerApp.MainPage", defaultName.Document.Root.GetAttribute("x:Class"));
    }

    [Fact]
    public void Save_Throws_WhenThereIsNoPath()
    {
        DesignerDocument document = CreateDocument();
        Assert.Throws<InvalidOperationException>(() => document.Save());
    }

    [Fact]
    public void SaveAs_ValidatesPathWritesWithoutBomAndRaisesChanged()
    {
        DesignerDocument document = CreateDocument();
        Assert.Throws<ArgumentException>(() => document.SaveAs(null!));
        Assert.Throws<ArgumentException>(() => document.SaveAs("   "));

        int changed = 0;
        document.Changed += (_, _) => changed++;
        string path = Path.Combine(TestFiles.TempDirectory(), "Saved.xaml");
        document.SaveAs(path);

        Assert.Equal(Path.GetFullPath(path), document.FilePath);
        Assert.False(document.IsDirty);
        Assert.Equal(1, changed);
        byte[] bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        Assert.Contains("<Label", File.ReadAllText(path));

        document.SetProperty(document.Document.Root, "Title", "Changed");
        Assert.True(document.IsDirty);
        document.Save();
        Assert.False(document.IsDirty);
        Assert.Contains("Title=\"Changed\"", File.ReadAllText(path));
    }

    [Fact]
    public void InsertElement_ValidatesParentAndCreatesControl()
    {
        DesignerDocument document = CreateDocument();
        XamlElement stack = document.Document.Root.Children[0];

        Assert.Throws<ArgumentNullException>(() => document.InsertElement(null!, "Label"));
        Assert.Throws<InvalidOperationException>(() => document.InsertElement(new XamlElement("Grid"), "Label"));
        Assert.Throws<ArgumentException>(() => document.InsertElement(stack, "NotAControl"));

        int changed = 0;
        document.Changed += (_, _) => changed++;
        XamlElement entry = document.InsertElement(stack, "Entry");
        Assert.Equal("Entry", entry.LocalName);
        Assert.Equal("Entry", entry.GetAttribute("Placeholder"));
        Assert.Same(entry, document.Selected);
        Assert.Same(stack, entry.Parent);
        Assert.Equal(2, stack.IndexOfChild(entry));
        Assert.True(document.IsDirty);
        Assert.True(document.CanUndo);
        Assert.Equal(1, changed);

        XamlElement image = document.InsertElement(stack, "Image", 0);
        Assert.Equal(0, stack.IndexOfChild(image));

        XamlElement label = document.InsertElement(stack, "Label", 999);
        Assert.Equal(stack.Children.Count - 1, stack.IndexOfChild(label));
    }

    [Fact]
    public void RemoveElement_HandlesNullRootDetachedAndSelection()
    {
        DesignerDocument document = CreateDocument();
        XamlElement root = document.Document.Root;
        XamlElement stack = root.Children[0];
        XamlElement label = stack.Children[0];
        XamlElement button = stack.Children[1];

        Assert.Throws<ArgumentNullException>(() => document.RemoveElement(null!));
        Assert.False(document.RemoveElement(root));
        Assert.False(document.RemoveElement(new XamlElement("Label")));

        document.Select(label);
        Assert.True(document.RemoveElement(label));
        Assert.Same(stack, document.Selected);
        Assert.Null(label.Parent);

        document.Select(button);
        Assert.True(document.RemoveElement(stack));
        Assert.Same(root, document.Selected);

        document.Undo();
        Assert.Same(root, document.Selected);
        Assert.Same(stack, root.Children[0]);

        document.Select(root);
        Assert.True(document.RemoveElement(root.Children[0]));
        Assert.Same(root, document.Selected);
    }

    [Fact]
    public void RemoveElement_WhenSelectionIsUnrelated_KeepsSelection()
    {
        DesignerDocument document = CreateDocument();
        XamlElement root = document.Document.Root;
        XamlElement stack = root.Children[0];
        XamlElement label = stack.Children[0];
        XamlElement button = stack.Children[1];

        document.Select(button);
        Assert.True(document.RemoveElement(label));
        Assert.Same(button, document.Selected);
    }

    [Fact]
    public void MoveElement_ValidatesArgumentsAndTargets()
    {
        DesignerDocument document = CreateDocument();
        XamlElement root = document.Document.Root;
        XamlElement stack = root.Children[0];
        XamlElement label = stack.Children[0];
        XamlElement button = stack.Children[1];
        XamlElement detached = new("Label");

        Assert.Throws<ArgumentNullException>(() => document.MoveElement(null!, stack, 0));
        Assert.Throws<ArgumentNullException>(() => document.MoveElement(label, null!, 0));
        Assert.False(document.MoveElement(root, stack, 0));
        Assert.False(document.MoveElement(detached, stack, 0));
        Assert.False(document.MoveElement(label, new XamlElement("Grid"), 0));
        Assert.False(document.MoveElement(label, label, 0));
        Assert.False(document.MoveElement(stack, label, 0));
        Assert.False(document.MoveElement(label, stack, 0));
    }

    [Fact]
    public void MoveElement_ReordersWithinSameParentAndAdjustsIndex()
    {
        DesignerDocument document = CreateDocument();
        XamlElement stack = document.Document.Root.Children[0];
        XamlElement label = stack.Children[0];
        XamlElement button = stack.Children[1];

        Assert.True(document.MoveElement(label, stack, 2));
        Assert.Equal(["Button", "Label"], stack.Children.Select(c => c.LocalName).ToArray());

        Assert.True(document.MoveElement(label, stack, 0));
        Assert.Equal(["Label", "Button"], stack.Children.Select(c => c.LocalName).ToArray());
    }

    [Fact]
    public void MoveElement_MovesAcrossParentsAndClampsIndex()
    {
        DesignerDocument document = CreateDocument();
        XamlElement root = document.Document.Root;
        XamlElement stack = root.Children[0];
        XamlElement button = stack.Children[1];
        XamlElement grid = document.InsertElement(root, "Grid");

        Assert.True(document.MoveElement(button, grid, 99));
        Assert.Same(grid, button.Parent);
        Assert.Single(grid.Children);
        Assert.DoesNotContain(button, stack.Children);

        document.Undo();
        Assert.Same(stack, button.Parent);
        Assert.Equal(1, stack.IndexOfChild(button));

        Assert.True(document.MoveElement(button, grid, -5));
        Assert.Equal(0, grid.IndexOfChild(button));
    }

    [Fact]
    public void SetProperty_ValidatesAndUpdatesAttributes()
    {
        DesignerDocument document = CreateDocument();
        XamlElement label = document.Document.FindByName("TitleLabel")!;

        Assert.Throws<ArgumentNullException>(() => document.SetProperty(null!, "Text", "x"));
        Assert.Throws<ArgumentException>(() => document.SetProperty(label, "  ", "x"));
        Assert.False(document.SetProperty(label, "Text", "Hello"));
        Assert.False(document.SetProperty(label, "Missing", null));

        Assert.True(document.SetProperty(label, "Text", "Updated"));
        Assert.Equal("Updated", label.GetAttribute("Text"));

        Assert.True(document.SetProperty(label, "x:Name", null));
        Assert.Null(label.GetAttribute("x:Name"));

        Assert.True(document.SetProperty(label, "Name", "Renamed"));
        Assert.Equal("Renamed", label.Name);

        Assert.True(document.SetProperty(label, "Text", string.Empty));
        Assert.Null(label.GetAttribute("Text"));
    }

    [Fact]
    public void SetProperties_ValidatesAndAppliesBatchAsOneUndoStep()
    {
        DesignerDocument document = CreateDocument();
        XamlElement label = document.Document.FindByName("TitleLabel")!;

        Assert.Throws<ArgumentNullException>(() => document.SetProperties(null!, new Dictionary<string, string?>()));
        Assert.Throws<ArgumentNullException>(() => document.SetProperties(label, null!));
        Assert.False(document.SetProperties(label, new Dictionary<string, string?>
        {
            ["Text"] = "Hello",
            ["Name"] = "TitleLabel",
            ["Missing"] = null,
        }));

        Assert.True(document.SetProperties(label, new Dictionary<string, string?>
        {
            ["Name"] = "Renamed",
            ["Text"] = "New",
            ["FontSize"] = "20",
        }));
        Assert.Equal("Renamed", label.Name);
        Assert.Equal("New", label.GetAttribute("Text"));
        Assert.Equal("20", label.GetAttribute("FontSize"));

        Assert.True(document.Undo());
        Assert.Equal("TitleLabel", label.Name);
        Assert.Equal("Hello", label.GetAttribute("Text"));
        Assert.Null(label.GetAttribute("FontSize"));
        Assert.False(document.CanUndo);

        Assert.True(document.Redo());
        Assert.Equal("New", label.GetAttribute("Text"));
        Assert.False(document.CanRedo);
    }

    [Fact]
    public void RenameElement_SetsXName()
    {
        DesignerDocument document = CreateDocument();
        XamlElement label = document.Document.FindByName("TitleLabel")!;

        Assert.False(document.RenameElement(label, "TitleLabel"));
        Assert.True(document.RenameElement(label, "NewName"));
        Assert.Equal("NewName", label.Name);
    }

    [Fact]
    public void Select_ValidatesRaisesChangedAndHandlesSameSelection()
    {
        DesignerDocument document = CreateDocument();
        XamlElement root = document.Document.Root;
        XamlElement label = document.Document.FindByName("TitleLabel")!;

        Assert.Throws<InvalidOperationException>(() => document.Select(new XamlElement("Label")));

        int changed = 0;
        document.Changed += (_, _) => changed++;
        document.Select(root);
        Assert.Equal(0, changed);
        Assert.Same(root, document.Selected);

        document.Select(label);
        Assert.Equal(1, changed);
        Assert.Same(label, document.Selected);

        document.Select(null);
        Assert.Equal(2, changed);
        Assert.Null(document.Selected);
    }

    [Fact]
    public void UndoAndRedo_HandleEmptyStacksAndCommands()
    {
        DesignerDocument document = CreateDocument();
        XamlElement stack = document.Document.Root.Children[0];
        XamlElement label = stack.Children[0];

        Assert.False(document.Undo());
        Assert.False(document.Redo());

        document.SetProperty(label, "Text", "Changed");
        Assert.True(document.Undo());
        Assert.Equal("Hello", label.GetAttribute("Text"));
        Assert.True(document.Redo());
        Assert.Equal("Changed", label.GetAttribute("Text"));

        Assert.True(document.Undo());
        document.SetProperty(label, "Text", "New branch");
        Assert.False(document.CanRedo);

        document.RemoveElement(label);
        Assert.True(document.Undo());
        Assert.Same(stack, label.Parent);

        XamlElement button = stack.Children[1];
        document.MoveElement(button, stack, 0);
        Assert.True(document.Undo());
        Assert.Equal(1, stack.IndexOfChild(button));
        Assert.True(document.Redo());
        Assert.Equal(0, stack.IndexOfChild(button));
    }

    [Fact]
    public void Undo_WhenSelectedElementWasRemoved_SelectsRoot()
    {
        DesignerDocument document = CreateDocument();
        XamlElement stack = document.Document.Root.Children[0];
        XamlElement entry = document.InsertElement(stack, "Entry");
        Assert.Same(entry, document.Selected);

        Assert.True(document.Undo());
        Assert.Same(document.Document.Root, document.Selected);

        Assert.True(document.Redo());
        Assert.Same(document.Document.Root, document.Selected);
        Assert.Same(stack, entry.Parent);
    }

    [Fact]
    public void IsInDocument_DetectsMembership()
    {
        DesignerDocument document = CreateDocument();
        XamlElement label = document.Document.FindByName("TitleLabel")!;

        Assert.True(document.IsInDocument(document.Document.Root));
        Assert.True(document.IsInDocument(label));
        Assert.False(document.IsInDocument(new XamlElement("Label")));
    }
}
