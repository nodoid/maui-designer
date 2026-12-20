using MauiDesigner.Core.Document;
using MauiDesigner.Core.Interaction;
using MauiDesigner.Core.Layout;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

public class DesignSurfaceTests
{
    private static DesignerDocument CreateDocument(string? xaml = null)
    {
        return new DesignerDocument(XamlDocument.Parse(xaml ?? TestFiles.SimplePage));
    }

    [Fact]
    public void Constructor_Throws_WhenDocumentIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new DesignSurface(null!));
    }

    [Fact]
    public void Layout_UsesViewportSize()
    {
        DesignSurface surface = new(CreateDocument());

        Assert.Equal(390, surface.ViewportWidth);
        Assert.Equal(844, surface.ViewportHeight);
        surface.ViewportWidth = 800;
        surface.ViewportHeight = 600;
        LayoutResult result = surface.Layout();
        Assert.Equal(800, result.Width);
        Assert.Equal(600, result.Height);
        Assert.Equal(new DesignRect(0, 0, 800, 600), result.GetBounds(surface.Layout().Bounds.Keys.First(e => e.Parent is null)));
    }

    [Fact]
    public void SelectAt_HitsElementsAndIgnoresMisses()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);
        XamlElement label = document.Document.FindByName("TitleLabel")!;
        XamlElement button = document.Document.FindByName("GoButton")!;
        XamlElement stack = document.Document.Root.Children[0];

        Assert.Same(label, surface.SelectAt(25, 25));
        Assert.Same(label, document.Selected);

        Assert.Same(button, surface.SelectAt(25, 60));
        Assert.Same(button, document.Selected);

        Assert.Same(stack, surface.SelectAt(25, 200));
        Assert.Same(stack, document.Selected);

        Assert.Null(surface.SelectAt(5000, 5000));
        Assert.Same(stack, document.Selected);
    }

    [Fact]
    public void MoveSelected_ReturnsFalse_WhenNothingOrRootSelected()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);

        Assert.False(surface.MoveSelected(10, 10));
        Assert.False(surface.PlaceSelected(10, 10));

        document.Select(null);
        Assert.False(surface.MoveSelected(10, 10));
        Assert.False(surface.PlaceSelected(10, 10));

        document.Select(document.Document.Root);
        Assert.False(surface.MoveSelected(10, 10));
        Assert.False(surface.PlaceSelected(10, 10));
    }

    [Fact]
    public void MoveSelected_UpdatesTranslationWithoutSnapping()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);
        XamlElement label = document.Document.FindByName("TitleLabel")!;
        document.Select(label);

        Assert.True(surface.MoveSelected(10, 20, 0));

        Assert.Equal("10", label.GetAttribute("TranslationX"));
        Assert.Equal("20", label.GetAttribute("TranslationY"));
        LayoutResult layout = surface.Layout();
        Assert.Equal(new DesignRect(30, 40, 350, 25), layout.GetBounds(label));

        Assert.True(surface.MoveSelected(10, 10, 0));
        Assert.Equal("20", label.GetAttribute("TranslationX"));
        Assert.Equal("30", label.GetAttribute("TranslationY"));
    }

    [Fact]
    public void PlaceSelected_CentersElementAtPoint()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);
        XamlElement label = document.Document.FindByName("TitleLabel")!;
        document.Select(label);

        Assert.True(surface.PlaceSelected(200, 300));

        Assert.Equal("5", label.GetAttribute("TranslationX"));
        Assert.Equal("267.5", label.GetAttribute("TranslationY"));
        LayoutResult layout = surface.Layout();
        Assert.Equal(new DesignRect(25, 287.5, 350, 25), layout.GetBounds(label));
    }

    [Fact]
    public void MoveSelected_DoesNotSnapBeyondThreshold()
    {
        DesignerDocument document = CreateDocument("""
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
                <Grid>
                    <Label x:Name="A" Text="A" WidthRequest="50" HeightRequest="20" HorizontalOptions="Start" VerticalOptions="Start" />
                    <Label x:Name="B" Grid.Column="1" Text="B" WidthRequest="50" HeightRequest="20" HorizontalOptions="Start" VerticalOptions="Start" />
                </Grid>
            </ContentPage>
            """);
        DesignSurface surface = new(document) { ViewportWidth = 400, ViewportHeight = 400 };
        XamlElement a = document.Document.FindByName("A")!;
        document.Select(a);

        Assert.True(surface.MoveSelected(100, 100, 4));
        Assert.Equal("100", a.GetAttribute("TranslationX"));
        Assert.Equal("100", a.GetAttribute("TranslationY"));

        Assert.True(surface.MoveSelected(10, 10, 0));
        Assert.Equal("110", a.GetAttribute("TranslationX"));
        Assert.Equal("110", a.GetAttribute("TranslationY"));
    }

    [Fact]
    public void MoveSelected_SnapsToParentAndSiblingEdges()
    {
        DesignerDocument document = CreateDocument("""
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
                <Grid>
                    <Label x:Name="A" Text="A" WidthRequest="50" HeightRequest="20" HorizontalOptions="Start" VerticalOptions="Start" />
                    <Label x:Name="B" Grid.Column="1" Text="B" WidthRequest="50" HeightRequest="20" HorizontalOptions="Start" VerticalOptions="Start" />
                </Grid>
            </ContentPage>
            """);
        DesignSurface surface = new(document) { ViewportWidth = 400, ViewportHeight = 400 };
        XamlElement a = document.Document.FindByName("A")!;
        document.Select(a);

        Assert.True(surface.MoveSelected(196, 6, 4));

        Assert.Equal("200", a.GetAttribute("TranslationX"));
        Assert.Equal("10", a.GetAttribute("TranslationY"));
        LayoutResult layout = surface.Layout();
        Assert.Equal(200, layout.GetBounds(a).X);
        Assert.Equal(10, layout.GetBounds(a).Y);
    }

    [Fact]
    public void MoveSelected_UpdatesAbsoluteLayoutBounds()
    {
        DesignerDocument document = CreateDocument("""
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
                <AbsoluteLayout>
                    <Label x:Name="Abs" AbsoluteLayout.LayoutBounds="10,20,50,20" Text="Abs" />
                    <Label x:Name="Short" AbsoluteLayout.LayoutBounds="10,20" Text="Short" />
                    <Label x:Name="Auto" AbsoluteLayout.LayoutBounds="Auto,Auto,50,20" Text="Auto" />
                    <Label x:Name="One" AbsoluteLayout.LayoutBounds="10" Text="One" />
                    <Label x:Name="Empty" AbsoluteLayout.LayoutBounds="10,,50,20" Text="Empty" />
                </AbsoluteLayout>
            </ContentPage>
            """);
        DesignSurface surface = new(document);
        XamlElement abs = document.Document.FindByName("Abs")!;
        XamlElement shortBounds = document.Document.FindByName("Short")!;
        XamlElement auto = document.Document.FindByName("Auto")!;

        document.Select(abs);
        Assert.True(surface.MoveSelected(5, 7, 0));
        Assert.Equal("15,27,50,20", abs.GetAttribute("AbsoluteLayout.LayoutBounds"));

        document.Select(shortBounds);
        Assert.True(surface.MoveSelected(5, 7, 0));
        Assert.Equal("15,27,Auto,Auto", shortBounds.GetAttribute("AbsoluteLayout.LayoutBounds"));

        document.Select(auto);
        Assert.True(surface.MoveSelected(5, 7, 0));
        Assert.Equal("5,7,50,20", auto.GetAttribute("AbsoluteLayout.LayoutBounds"));

        document.Select(document.Document.FindByName("One")!);
        Assert.True(surface.MoveSelected(5, 7, 0));
        Assert.Equal("15,7,Auto,Auto", document.Document.FindByName("One")!.GetAttribute("AbsoluteLayout.LayoutBounds"));

        document.Select(document.Document.FindByName("Empty")!);
        Assert.True(surface.MoveSelected(5, 7, 0));
        Assert.Equal("15,7,50,20", document.Document.FindByName("Empty")!.GetAttribute("AbsoluteLayout.LayoutBounds"));
    }

    [Fact]
    public void ResizeSelected_ReturnsFalse_WhenNothingOrRootSelected()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);

        Assert.False(surface.ResizeSelected(10, 10));

        document.Select(null);
        Assert.False(surface.ResizeSelected(10, 10));

        document.Select(document.Document.Root);
        Assert.False(surface.ResizeSelected(10, 10));
    }

    [Fact]
    public void ResizeSelected_SetsRoundedSizeRequestsWithMinimumOne()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);
        XamlElement label = document.Document.FindByName("TitleLabel")!;
        document.Select(label);

        Assert.True(surface.ResizeSelected(120.4, 40.6));
        Assert.Equal("120", label.GetAttribute("WidthRequest"));
        Assert.Equal("41", label.GetAttribute("HeightRequest"));

        Assert.True(surface.ResizeSelected(0.1, -5));
        Assert.Equal("1", label.GetAttribute("WidthRequest"));
        Assert.Equal("1", label.GetAttribute("HeightRequest"));

        Assert.False(surface.ResizeSelected(1, 1));
    }

    [Fact]
    public void ResizeSelected_MovesElementWhenFrameChanges()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);
        XamlElement label = document.Document.FindByName("TitleLabel")!;
        document.Select(label);

        Assert.True(surface.ResizeSelected(120.4, 40.6, -20, -10));
        Assert.Equal("120", label.GetAttribute("WidthRequest"));
        Assert.Equal("41", label.GetAttribute("HeightRequest"));
        Assert.Equal("-20", label.GetAttribute("TranslationX"));
        Assert.Equal("-10", label.GetAttribute("TranslationY"));

        Assert.True(surface.ResizeSelected(120, 41, 5, 5));
        Assert.Equal("-15", label.GetAttribute("TranslationX"));
        Assert.Equal("-5", label.GetAttribute("TranslationY"));
    }

    [Fact]
    public void GetSnapLines_ReturnsEmptyWithoutSelectionAndLinesWithSelection()
    {
        DesignerDocument document = CreateDocument();
        DesignSurface surface = new(document);

        document.Select(null);
        Assert.Empty(surface.GetSnapLines());

        document.Select(document.Document.FindByName("TitleLabel")!);
        IReadOnlyList<SnapLine> lines = surface.GetSnapLines();
        Assert.Equal(12, lines.Count);
        Assert.Contains(lines, l => l.Source == "VerticalStackLayout");
        Assert.Contains(lines, l => l.Source == "GoButton");
    }
}
