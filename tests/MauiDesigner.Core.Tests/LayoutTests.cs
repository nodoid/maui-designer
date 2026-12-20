using MauiDesigner.Core.Layout;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

internal static class LayoutPage
{
    public static XamlDocument Parse(string body, string pageAttributes = "")
    {
        return XamlDocument.Parse($"""
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" {pageAttributes}>
            {body}
            </ContentPage>
            """);
    }

    public static XamlDocument ParseElement(string element)
    {
        return Parse(element);
    }
}

public class GeometryTests
{
    [Fact]
    public void DesignRect_ComputesEdgesAndContains()
    {
        DesignRect rect = new(10, 20, 100, 50);

        Assert.Equal(110, rect.Right);
        Assert.Equal(70, rect.Bottom);
        Assert.True(rect.Contains(10, 20));
        Assert.True(rect.Contains(110, 70));
        Assert.False(rect.Contains(9, 20));
        Assert.False(rect.Contains(111, 20));
        Assert.False(rect.Contains(10, 71));
    }

    [Fact]
    public void DesignRect_DeflateShrinksAndClampsAtZero()
    {
        DesignRect rect = new(10, 20, 100, 50);

        Assert.Equal(new DesignRect(15, 25, 80, 30), rect.Deflate(5, 5, 15, 15));
        Assert.Equal(new DesignRect(210, 220, 0, 0), rect.Deflate(200, 200, 200, 200));
        Assert.Equal(new DesignRect(12, 24, 92, 42), rect.Deflate(new Thickness(2, 4, 6, 4)));
    }

    [Fact]
    public void Thickness_ParseHandlesAllForms()
    {
        Assert.Equal(Thickness.Zero, Thickness.Parse(null));
        Assert.Equal(Thickness.Zero, Thickness.Parse("   "));
        Assert.Equal(new Thickness(5, 5, 5, 5), Thickness.Parse("5"));
        Assert.Equal(new Thickness(5, 10, 5, 10), Thickness.Parse("5,10"));
        Assert.Equal(new Thickness(1, 2, 3, 4), Thickness.Parse("1, 2, 3, 4"));
        Assert.Equal(new Thickness(1, 2, 3, 4), Thickness.Parse("1,2,3,4,5"));
        Assert.Equal(Thickness.Zero, Thickness.Parse("1,2,3"));
        Assert.Equal(new Thickness(0, 2, 0, 2), Thickness.Parse("bad,2"));
        Assert.Equal(30, new Thickness(10, 5, 20, 7).Horizontal);
        Assert.Equal(12, new Thickness(10, 5, 20, 7).Vertical);
    }

    [Theory]
    [InlineData(null, 1, GridLengthUnit.Star)]
    [InlineData("  ", 1, GridLengthUnit.Star)]
    [InlineData("Auto", 0, GridLengthUnit.Auto)]
    [InlineData("auto", 0, GridLengthUnit.Auto)]
    [InlineData("*", 1, GridLengthUnit.Star)]
    [InlineData("2.5*", 2.5, GridLengthUnit.Star)]
    [InlineData("bad*", 1, GridLengthUnit.Star)]
    [InlineData("100", 100, GridLengthUnit.Absolute)]
    [InlineData("bad", 1, GridLengthUnit.Star)]
    public void GridLength_Parse(string? value, double expectedValue, GridLengthUnit expectedUnit)
    {
        GridLength length = GridLength.Parse(value);

        Assert.Equal(expectedValue, length.Value);
        Assert.Equal(expectedUnit, length.Unit);
    }

    [Fact]
    public void SnapLine_RecordStoresValues()
    {
        SnapLine line = new(SnapOrientation.Horizontal, 12.5, "Label");
        Assert.Equal(SnapOrientation.Horizontal, line.Orientation);
        Assert.Equal(12.5, line.Position);
        Assert.Equal("Label", line.Source);
    }
}

public class LayoutResultTests
{
    [Fact]
    public void BoundsAccessors_HandleFoundAndMissingElements()
    {
        XamlElement root = new("Grid");
        XamlElement child = new("Label");
        XamlElement other = new("Button");
        root.AddChild(child);
        LayoutResult result = new(new Dictionary<XamlElement, DesignRect> { [root] = new(0, 0, 100, 100), [child] = new(10, 10, 20, 20) }, 100, 100);

        Assert.True(result.TryGetBounds(child, out DesignRect childRect));
        Assert.Equal(new DesignRect(10, 10, 20, 20), childRect);
        Assert.False(result.TryGetBounds(other, out _));
        Assert.Equal(new DesignRect(10, 10, 20, 20), result.GetBounds(child));
        Assert.Equal(default, result.GetBounds(other));
        Assert.Equal(100, result.Width);
        Assert.Equal(100, result.Height);
        Assert.Same(result.Bounds, result.Bounds);
    }

    [Fact]
    public void HitTest_FindsDeepestTopmostElementOrNull()
    {
        XamlElement root = new("Grid");
        XamlElement first = new("Label");
        XamlElement second = new("Button");
        XamlElement nested = new("Label");
        XamlElement missing = new("Label");
        root.AddChild(first);
        root.AddChild(second);
        first.AddChild(nested);
        first.AddChild(missing);
        LayoutResult result = new(new Dictionary<XamlElement, DesignRect>
        {
            [root] = new(0, 0, 200, 200),
            [first] = new(10, 10, 60, 60),
            [second] = new(150, 150, 20, 20),
            [nested] = new(20, 20, 20, 20),
        }, 200, 200);

        Assert.Same(nested, result.HitTest(25, 25));
        Assert.Same(first, result.HitTest(15, 15));
        Assert.Same(second, result.HitTest(155, 155));
        Assert.Same(root, result.HitTest(190, 190));
        Assert.Null(result.HitTest(500, 500));
        Assert.Same(first, result.HitTest(65, 65));
    }

    [Fact]
    public void HitTest_ReturnsNull_WhenNoRootBoundsRegistered()
    {
        XamlElement root = new("Grid");
        LayoutResult result = new([], 100, 100);
        Assert.Null(result.HitTest(1, 1));
        Assert.Null(result.GetSnapLines(root).FirstOrDefault());
    }

    [Fact]
    public void GetSnapLines_Throws_WhenElementIsNull()
    {
        LayoutResult result = new([], 100, 100);
        Assert.Throws<ArgumentNullException>(() => result.GetSnapLines(null!));
    }

    [Fact]
    public void GetSnapLines_ReturnsEmpty_ForRootOrParentWithoutBounds()
    {
        XamlElement root = new("Grid");
        XamlElement child = new("Label");
        root.AddChild(child);
        LayoutResult empty = new([], 100, 100);
        Assert.Empty(empty.GetSnapLines(root));
        Assert.Empty(empty.GetSnapLines(child));

        LayoutResult rootOnly = new(new Dictionary<XamlElement, DesignRect> { [root] = new(0, 0, 100, 100) }, 100, 100);
        Assert.Empty(rootOnly.GetSnapLines(root));
    }

    [Fact]
    public void GetSnapLines_ReturnsParentAndSiblingLines_SkippingMissingAndSelf()
    {
        XamlElement root = new("Grid");
        XamlElement a = new("Label");
        XamlElement b = new("Button");
        XamlElement missing = new("Label");
        a.SetAttribute("x:Name", "A");
        root.AddChild(a);
        root.AddChild(b);
        root.AddChild(missing);
        LayoutResult result = new(new Dictionary<XamlElement, DesignRect>
        {
            [root] = new(0, 0, 200, 100),
            [a] = new(10, 10, 50, 20),
            [b] = new(80, 40, 40, 30),
        }, 200, 100);

        IReadOnlyList<SnapLine> lines = result.GetSnapLines(a);

        Assert.Equal(12, lines.Count);
        Assert.Contains(lines, l => l.Orientation == SnapOrientation.Vertical && l.Position == 0 && l.Source == "Grid");
        Assert.Contains(lines, l => l.Orientation == SnapOrientation.Vertical && l.Position == 100 && l.Source == "Grid");
        Assert.Contains(lines, l => l.Orientation == SnapOrientation.Horizontal && l.Position == 50 && l.Source == "Grid");
        Assert.Contains(lines, l => l.Orientation == SnapOrientation.Vertical && l.Position == 80 && l.Source == "Button");
        Assert.Contains(lines, l => l.Orientation == SnapOrientation.Vertical && l.Position == 100 && l.Source == "Button");
        Assert.Contains(lines, l => l.Orientation == SnapOrientation.Horizontal && l.Position == 70 && l.Source == "Button");
        Assert.DoesNotContain(lines, l => l.Position == 10 && l.Source == "Label");
    }
}

public class LayoutEngineTests
{
    private static readonly LayoutEngine _engine = new();

    [Fact]
    public void Layout_Throws_WhenDocumentIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _engine.Layout(null!, 100, 100));
    }

    [Fact]
    public void Layout_ContentPage_StacksChildrenWithPaddingAndSpacing()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout Padding="5" Spacing="5">
                <Label Text="Hello" />
                <Button Text="Go" />
            </VerticalStackLayout>
            """, "Padding=\"10\"");

        LayoutResult result = _engine.Layout(document, 300, 500);

        Assert.Equal(new DesignRect(0, 0, 300, 500), result.GetBounds(document.Root));
        XamlElement stack = document.Root.Children[0];
        Assert.Equal(new DesignRect(10, 10, 280, 480), result.GetBounds(stack));
        Assert.Equal(new DesignRect(15, 15, 270, 25), result.GetBounds(stack.Children[0]));
        Assert.Equal(new DesignRect(15, 45, 270, 40), result.GetBounds(stack.Children[1]));
    }

    [Fact]
    public void Layout_AppliesMarginRequestsAndAlignment()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Label Text="Hello" Margin="1,2,3,4" HorizontalOptions="Center" WidthRequest="100" HeightRequest="30" />
                <Label Text="End" HorizontalOptions="End" VerticalOptions="Center" WidthRequest="50" HeightRequest="20" />
                <Label Text="Start" HorizontalOptions="Start" WidthRequest="40" />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 500);

        XamlElement stack = document.Root.Children[0];
        Assert.Equal(new DesignRect(99, 2, 100, 30), result.GetBounds(stack.Children[0]));
        Assert.Equal(new DesignRect(250, 36, 50, 20), result.GetBounds(stack.Children[1]));
        Assert.Equal(new DesignRect(0, 56, 40, 25), result.GetBounds(stack.Children[2]));
    }

    [Fact]
    public void Layout_HorizontalStack_UsesSpacingPaddingAndOptions()
    {
        XamlDocument document = LayoutPage.Parse("""
            <HorizontalStackLayout Padding="5" Spacing="10" HeightRequest="120">
                <Label Text="Hello" VerticalOptions="Start" />
                <Button Text="Go" VerticalOptions="End" />
            </HorizontalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 200);

        XamlElement stack = document.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 300, 120), result.GetBounds(stack));
        Assert.Equal(new DesignRect(5, 5, 50, 25), result.GetBounds(stack.Children[0]));
        Assert.Equal(new DesignRect(65, 75, 88, 40), result.GetBounds(stack.Children[1]));
    }

    [Fact]
    public void Layout_StackLayout_SupportsVerticalAndHorizontalOrientation()
    {
        XamlDocument vertical = LayoutPage.Parse("""
            <StackLayout Spacing="2">
                <Label Text="A" HeightRequest="10" />
                <Label Text="B" HeightRequest="20" />
            </StackLayout>
            """);
        LayoutResult verticalResult = _engine.Layout(vertical, 100, 100);
        XamlElement verticalStack = vertical.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 100, 10), verticalResult.GetBounds(verticalStack.Children[0]));
        Assert.Equal(new DesignRect(0, 12, 100, 20), verticalResult.GetBounds(verticalStack.Children[1]));

        XamlDocument horizontal = LayoutPage.Parse("""
            <StackLayout Orientation="Horizontal" Spacing="2">
                <Button Text="A" WidthRequest="10" />
                <Button Text="B" WidthRequest="20" VerticalOptions="Start" />
            </StackLayout>
            """);
        LayoutResult horizontalResult = _engine.Layout(horizontal, 100, 100);
        XamlElement horizontalStack = horizontal.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 10, 100), horizontalResult.GetBounds(horizontalStack.Children[0]));
        Assert.Equal(new DesignRect(12, 0, 20, 40), horizontalResult.GetBounds(horizontalStack.Children[1]));
    }

    [Fact]
    public void Layout_EmptyStacksAndContainers_UseFallbackSize()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <VerticalStackLayout />
                <HorizontalStackLayout />
                <Grid />
                <Border />
                <ScrollView />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 260, 400);

        XamlElement stack = document.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 260, 60), result.GetBounds(stack.Children[0]));
        Assert.Equal(new DesignRect(0, 60, 260, 60), result.GetBounds(stack.Children[1]));
        Assert.Equal(new DesignRect(0, 120, 260, 60), result.GetBounds(stack.Children[2]));
        Assert.Equal(new DesignRect(0, 180, 260, 60), result.GetBounds(stack.Children[3]));
        Assert.Equal(new DesignRect(0, 240, 260, 60), result.GetBounds(stack.Children[4]));
    }

    [Fact]
    public void Layout_Grid_DistributesAutoStarAndAbsoluteTracks()
    {
        XamlDocument document = LayoutPage.Parse("""
            <Grid RowDefinitions="Auto,*,50" ColumnDefinitions="100,2*" RowSpacing="10" ColumnSpacing="5" Padding="10">
                <Label Grid.Row="0" Grid.Column="0" Text="A" />
                <Button Grid.Row="1" Grid.Column="1" Text="B" />
                <BoxView Grid.Row="2" Grid.Column="0" Grid.ColumnSpan="2" />
            </Grid>
            """);

        LayoutResult result = _engine.Layout(document, 410, 610);

        XamlElement grid = document.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 410, 610), result.GetBounds(grid));
        Assert.Equal(new DesignRect(10, 10, 100, 25), result.GetBounds(grid.Children[0]));
        Assert.Equal(new DesignRect(115, 45, 285, 495), result.GetBounds(grid.Children[1]));
        Assert.Equal(new DesignRect(10, 550, 390, 50), result.GetBounds(grid.Children[2]));
    }

    [Fact]
    public void Layout_Grid_DefaultTracksFillCellAndClampSpans()
    {
        XamlDocument document = LayoutPage.Parse("""
            <Grid>
                <Label Grid.Row="5" Grid.Column="5" Grid.RowSpan="9" Grid.ColumnSpan="9" Text="Hi" />
            </Grid>
            """);

        LayoutResult result = _engine.Layout(document, 300, 200);

        XamlElement grid = document.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 300, 200), result.GetBounds(grid.Children[0]));
    }

    [Fact]
    public void Layout_Grid_MeasuresAutoRowsFromNestedContainersAndSkipsSpanningChildren()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Grid RowDefinitions="Auto,Auto" ColumnDefinitions="*,*">
                    <VerticalStackLayout Grid.Row="0" Grid.Column="0">
                        <Label Text="One" />
                        <Label Text="Two" />
                    </VerticalStackLayout>
                    <Label Grid.Row="1" Grid.Column="0" Grid.ColumnSpan="2" Text="Span" />
                    <Label Grid.Row="0" Grid.Column="1" Grid.RowSpan="2" Text="Tall" />
                </Grid>
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 400);

        XamlElement stack = document.Root.Children[0];
        XamlElement grid = stack.Children[0];
        Assert.Equal(new DesignRect(0, 0, 300, 75), result.GetBounds(grid));
        Assert.Equal(new DesignRect(0, 0, 150, 50), result.GetBounds(grid.Children[0]));
        Assert.Equal(new DesignRect(0, 0, 150, 25), result.GetBounds(grid.Children[0].Children[0]));
        Assert.Equal(new DesignRect(0, 25, 150, 25), result.GetBounds(grid.Children[0].Children[1]));
        Assert.Equal(new DesignRect(0, 50, 300, 25), result.GetBounds(grid.Children[1]));
        Assert.Equal(new DesignRect(150, 0, 150, 75), result.GetBounds(grid.Children[2]));
    }

    [Fact]
    public void Layout_Grid_HonoursExplicitSizeRequests()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Grid WidthRequest="150" HeightRequest="80" RowDefinitions="*,*" ColumnDefinitions="*,*">
                    <Label Grid.Row="0" Grid.Column="0" Text="A" />
                    <Label Grid.Row="0" Grid.Column="1" Text="B" />
                </Grid>
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 400);

        XamlElement grid = document.Root.Children[0].Children[0];
        Assert.Equal(new DesignRect(0, 0, 150, 80), result.GetBounds(grid));
        Assert.Equal(new DesignRect(75, 0, 75, 40), result.GetBounds(grid.Children[1]));
    }

    [Fact]
    public void Layout_Grid_SkipsPropertyElements()
    {
        XamlDocument document = LayoutPage.Parse("""
            <Grid>
                <Grid.RowDefinitions>
                    <RowDefinition Height="*" />
                </Grid.RowDefinitions>
                <Label Text="A" />
            </Grid>
            """);

        LayoutResult result = _engine.Layout(document, 300, 200);

        XamlElement grid = document.Root.Children[0];
        XamlElement propertyElement = grid.Children[0];
        Assert.True(propertyElement.IsPropertyElement);
        Assert.False(result.TryGetBounds(propertyElement, out _));
        Assert.Equal(new DesignRect(0, 0, 300, 200), result.GetBounds(grid.Children[1]));
    }

    [Fact]
    public void Layout_AbsoluteLayout_HandlesAbsoluteProportionalAndAutoBounds()
    {
        XamlDocument document = LayoutPage.Parse("""
            <AbsoluteLayout WidthRequest="200" HeightRequest="100" Padding="10">
                <Label AbsoluteLayout.LayoutBounds="5,6,50,20" Text="A" />
                <Label AbsoluteLayout.LayoutBounds="0.5,0.5,0.5,0.5" AbsoluteLayout.LayoutFlags="All" Text="B" />
                <Label AbsoluteLayout.LayoutBounds="0.25,20,40,Auto" AbsoluteLayout.LayoutFlags="XProportional" Text="C" />
                <Label AbsoluteLayout.LayoutBounds="10,0.5,40,10" AbsoluteLayout.LayoutFlags="YProportional" Text="D" />
                <Label AbsoluteLayout.LayoutBounds="10,10,0.5,10" AbsoluteLayout.LayoutFlags="WidthProportional" Text="E" />
                <Label AbsoluteLayout.LayoutBounds="10,10,20,0.5" AbsoluteLayout.LayoutFlags="HeightProportional" Text="F" />
                <Label AbsoluteLayout.LayoutBounds="0.5,0.5,20,10" AbsoluteLayout.LayoutFlags="PositionProportional" Text="G" />
                <Label AbsoluteLayout.LayoutBounds="10,10,0.5,0.5" AbsoluteLayout.LayoutFlags="SizeProportional" Text="H" />
                <Label LayoutBounds="1,2,3,4" LayoutFlags="None" Text="I" />
                <Label AbsoluteLayout.LayoutBounds="Auto,7,30,Auto" Text="J" />
                <Label AbsoluteLayout.LayoutBounds="bad" Text="K" />
            </AbsoluteLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 200);

        XamlElement layout = document.Root.Children[0];
        Assert.Equal(new DesignRect(15, 16, 50, 20), result.GetBounds(layout.Children[0]));
        Assert.Equal(new DesignRect(100, 50, 90, 40), result.GetBounds(layout.Children[1]));
        Assert.Equal(new DesignRect(55, 30, 40, 25), result.GetBounds(layout.Children[2]));
        Assert.Equal(new DesignRect(20, 50, 40, 10), result.GetBounds(layout.Children[3]));
        Assert.Equal(new DesignRect(20, 20, 90, 10), result.GetBounds(layout.Children[4]));
        Assert.Equal(new DesignRect(20, 20, 20, 40), result.GetBounds(layout.Children[5]));
        Assert.Equal(new DesignRect(100, 50, 20, 10), result.GetBounds(layout.Children[6]));
        Assert.Equal(new DesignRect(20, 20, 90, 40), result.GetBounds(layout.Children[7]));
        Assert.Equal(new DesignRect(11, 12, 3, 4), result.GetBounds(layout.Children[8]));
        Assert.Equal(new DesignRect(10, 17, 30, 25), result.GetBounds(layout.Children[9]));
        Assert.Equal(new DesignRect(10, 10, 20, 25), result.GetBounds(layout.Children[10]));
    }

    [Fact]
    public void Layout_FlexLayout_WrapsItemsAndSupportsColumnDirection()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <FlexLayout WidthRequest="120" HeightRequest="100" Wrap="Wrap">
                    <BoxView WidthRequest="60" HeightRequest="30" />
                    <BoxView WidthRequest="60" HeightRequest="30" />
                    <BoxView WidthRequest="60" HeightRequest="30" />
                </FlexLayout>
                <FlexLayout Direction="Column" WidthRequest="100" HeightRequest="80">
                    <Label Text="A" HeightRequest="10" />
                    <Label Text="B" HeightRequest="10" />
                </FlexLayout>
                <FlexLayout Direction="RowReverse" WidthRequest="100" HeightRequest="40">
                    <BoxView WidthRequest="20" HeightRequest="20" />
                </FlexLayout>
                <FlexLayout Direction="ColumnReverse" WidthRequest="100" HeightRequest="40">
                    <BoxView WidthRequest="20" HeightRequest="20" />
                </FlexLayout>
                <FlexLayout Padding="5" Wrap="NoWrap" WidthRequest="100" HeightRequest="40">
                    <BoxView WidthRequest="20" HeightRequest="20" />
                </FlexLayout>
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 600);

        XamlElement stack = document.Root.Children[0];
        XamlElement wrap = stack.Children[0];
        Assert.Equal(new DesignRect(0, 0, 60, 30), result.GetBounds(wrap.Children[0]));
        Assert.Equal(new DesignRect(60, 0, 60, 30), result.GetBounds(wrap.Children[1]));
        Assert.Equal(new DesignRect(0, 30, 60, 30), result.GetBounds(wrap.Children[2]));

        XamlElement column = stack.Children[1];
        Assert.Equal(new DesignRect(0, 100, 100, 10), result.GetBounds(column.Children[0]));
        Assert.Equal(new DesignRect(0, 110, 100, 10), result.GetBounds(column.Children[1]));
        Assert.Equal(new DesignRect(0, 180, 20, 20), result.GetBounds(stack.Children[2].Children[0]));
        Assert.Equal(new DesignRect(0, 220, 20, 20), result.GetBounds(stack.Children[3].Children[0]));
        Assert.Equal(new DesignRect(5, 265, 20, 20), result.GetBounds(stack.Children[4].Children[0]));
    }

    [Theory]
    [InlineData("Border", "8")]
    [InlineData("Frame", "10")]
    [InlineData("ContentView", "0")]
    [InlineData("ScrollView", "0")]
    [InlineData("RefreshView", "0")]
    [InlineData("SwipeView", "0")]
    public void Layout_SingleChildContainers_ArrangeChildInsidePadding(string type, string padding)
    {
        XamlDocument document = LayoutPage.Parse($"""
            <VerticalStackLayout>
                <{type} Padding="{padding}">
                    <Label Text="Hello" />
                </{type}>
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 400);

        XamlElement container = document.Root.Children[0].Children[0];
        double p = double.Parse(padding, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(new DesignRect(0, 0, 300, 25 + 2 * p), result.GetBounds(container));
        Assert.Equal(new DesignRect(p, p, 300 - 2 * p, 25), result.GetBounds(container.Children[0]));
    }

    [Fact]
    public void Layout_ContainerWithChildMargin_IncludesMarginInDesiredSize()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Border Padding="4">
                    <Label Text="Hello" Margin="2,3,4,5" />
                </Border>
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 400);

        XamlElement border = document.Root.Children[0].Children[0];
        Assert.Equal(new DesignRect(0, 0, 300, 25 + 8 + 8), result.GetBounds(border));
        Assert.Equal(new DesignRect(6, 7, 286, 25), result.GetBounds(border.Children[0]));
    }

    [Fact]
    public void Layout_Leaves_UseControlSpecificDesiredSizes()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Label  HorizontalOptions="Start" />
                <Label Text="Hello"  HorizontalOptions="Start" />
                <Label Text="Hello" FontSize="20"  HorizontalOptions="Start" />
                <Label>Text content</Label>
                <Label Text="Line1&#10;Line2"  HorizontalOptions="Start" />
                <Button  HorizontalOptions="Start" />
                <Button Text="Go" FontSize="10"  HorizontalOptions="Start" />
                <Entry  HorizontalOptions="Start" />
                <SearchBar  HorizontalOptions="Start" />
                <Picker  HorizontalOptions="Start" />
                <DatePicker  HorizontalOptions="Start" />
                <TimePicker  HorizontalOptions="Start" />
                <Editor  HorizontalOptions="Start" />
                <Stepper  HorizontalOptions="Start" />
                <Slider  HorizontalOptions="Start" />
                <Switch  HorizontalOptions="Start" />
                <CheckBox  HorizontalOptions="Start" />
                <RadioButton  HorizontalOptions="Start" />
                <ActivityIndicator  HorizontalOptions="Start" />
                <ProgressBar  HorizontalOptions="Start" />
                <BoxView  HorizontalOptions="Start" />
                <Image  HorizontalOptions="Start" />
                <ImageButton  HorizontalOptions="Start" />
                <WebView  HorizontalOptions="Start" />
                <GraphicsView  HorizontalOptions="Start" />
                <CollectionView  HorizontalOptions="Start" />
                <ListView  HorizontalOptions="Start" />
                <CarouselView  HorizontalOptions="Start" />
                <IndicatorView  HorizontalOptions="Start" />
                <Rectangle  HorizontalOptions="Start" />
                <Ellipse  HorizontalOptions="Start" />
                <RoundRectangle  HorizontalOptions="Start" />
                <Line  HorizontalOptions="Start" />
                <Path  HorizontalOptions="Start" />
                <Polygon  HorizontalOptions="Start" />
                <Polyline  HorizontalOptions="Start" />
                <CustomControl  HorizontalOptions="Start" />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 400, 2000);
        IReadOnlyList<XamlElement> leaves = document.Root.Children[0].Children;

        Assert.Equal(25, result.GetBounds(leaves[0]).Height);
        Assert.Equal(50, result.GetBounds(leaves[1]).Width);
        Assert.Equal(34, result.GetBounds(leaves[2]).Height);
        Assert.Equal(25, result.GetBounds(leaves[3]).Height);
        Assert.Equal(46, result.GetBounds(leaves[4]).Height);
        Assert.Equal(88, result.GetBounds(leaves[5]).Width);
        Assert.Equal(40, result.GetBounds(leaves[5]).Height);
        Assert.Equal(88, result.GetBounds(leaves[6]).Width);
        Assert.Equal(40, result.GetBounds(leaves[7]).Height);
        Assert.Equal(40, result.GetBounds(leaves[8]).Height);
        Assert.Equal(40, result.GetBounds(leaves[9]).Height);
        Assert.Equal(40, result.GetBounds(leaves[10]).Height);
        Assert.Equal(40, result.GetBounds(leaves[11]).Height);
        Assert.Equal(80, result.GetBounds(leaves[12]).Height);
        Assert.Equal(32, result.GetBounds(leaves[13]).Height);
        Assert.Equal(32, result.GetBounds(leaves[14]).Height);
        Assert.Equal(32, result.GetBounds(leaves[15]).Height);
        Assert.Equal(32, result.GetBounds(leaves[16]).Height);
        Assert.Equal(32, result.GetBounds(leaves[17]).Height);
        Assert.Equal(32, result.GetBounds(leaves[18]).Height);
        Assert.Equal(8, result.GetBounds(leaves[19]).Height);
        Assert.Equal(40, result.GetBounds(leaves[20]).Height);
        Assert.Equal(100, result.GetBounds(leaves[21]).Height);
        Assert.Equal(100, result.GetBounds(leaves[22]).Height);
        Assert.Equal(200, result.GetBounds(leaves[23]).Height);
        Assert.Equal(200, result.GetBounds(leaves[24]).Height);
        Assert.Equal(200, result.GetBounds(leaves[25]).Height);
        Assert.Equal(200, result.GetBounds(leaves[26]).Height);
        Assert.Equal(200, result.GetBounds(leaves[27]).Height);
        Assert.Equal(20, result.GetBounds(leaves[28]).Height);
        Assert.Equal(60, result.GetBounds(leaves[29]).Height);
        Assert.Equal(60, result.GetBounds(leaves[30]).Height);
        Assert.Equal(60, result.GetBounds(leaves[31]).Height);
        Assert.Equal(1, result.GetBounds(leaves[32]).Height);
        Assert.Equal(80, result.GetBounds(leaves[33]).Height);
        Assert.Equal(80, result.GetBounds(leaves[34]).Height);
        Assert.Equal(80, result.GetBounds(leaves[35]).Height);
        Assert.Equal(40, result.GetBounds(leaves[36]).Height);
    }

    [Fact]
    public void Layout_WidthAndHeightRequestsOverrideMeasure()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Label Text="Hello" WidthRequest="150" HeightRequest="33" HorizontalOptions="Start" VerticalOptions="Start" />
                <Label Text="Hello" WidthRequest="120" HorizontalOptions="Start" VerticalOptions="Start" />
                <Label Text="Hello" HeightRequest="44" HorizontalOptions="Start" VerticalOptions="Start" />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 500);

        XamlElement stack = document.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 150, 33), result.GetBounds(stack.Children[0]));
        Assert.Equal(new DesignRect(0, 33, 120, 25), result.GetBounds(stack.Children[1]));
        Assert.Equal(new DesignRect(0, 58, 50, 44), result.GetBounds(stack.Children[2]));
    }

    [Fact]
    public void Layout_UnknownContainer_StacksChildrenVertically()
    {
        XamlDocument document = LayoutPage.Parse("""
            <CustomContainer>
                <Label Text="A" HeightRequest="10" />
                <Label Text="B" HeightRequest="20" />
            </CustomContainer>
            """);

        LayoutResult result = _engine.Layout(document, 100, 100);

        XamlElement container = document.Root.Children[0];
        Assert.Equal(new DesignRect(0, 0, 100, 10), result.GetBounds(container.Children[0]));
        Assert.Equal(new DesignRect(0, 10, 100, 20), result.GetBounds(container.Children[1]));
    }

    [Fact]
    public void Layout_ContentPageWithoutContent_DoesNotArrangeChildren()
    {
        XamlDocument document = LayoutPage.Parse("   ");
        LayoutResult result = _engine.Layout(document, 320, 640);

        Assert.Equal(new DesignRect(0, 0, 320, 640), result.GetBounds(document.Root));
        Assert.Single(result.Bounds);
    }

    [Fact]
    public void Layout_GridInStack_MeasuresAutoAndStarRowsAsContent()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Grid RowDefinitions="Auto,*" ColumnDefinitions="Auto,Auto" RowSpacing="4" ColumnSpacing="4" Padding="2">
                    <Label Grid.Row="0" Grid.Column="0" Text="A" />
                    <Label Grid.Row="1" Grid.Column="1" Text="B" />
                </Grid>
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 400);

        XamlElement grid = document.Root.Children[0].Children[0];
        Assert.Equal(25 + 4 + 25 + 4, result.GetBounds(grid).Height);
        Assert.Equal(new DesignRect(2, 2, 20, 25), result.GetBounds(grid.Children[0]));
        Assert.Equal(new DesignRect(26, 31, 20, 25), result.GetBounds(grid.Children[1]));
    }

    [Fact]
    public void Layout_VerticalStackWithSingleChildAndPadding()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout Padding="3,4,5,6">
                <Label Text="Only" HorizontalOptions="Center" WidthRequest="40" />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 200, 200);

        XamlElement stack = document.Root.Children[0];
        Assert.Equal(new DesignRect(79, 4, 40, 25), result.GetBounds(stack.Children[0]));
    }

    [Fact]
    public void Layout_ViewportIsClampedToAtLeastOnePixel()
    {
        XamlDocument document = LayoutPage.Parse("   ");
        LayoutResult result = _engine.Layout(document, 0, -5);

        Assert.Equal(1, result.Width);
        Assert.Equal(1, result.Height);
        Assert.Equal(new DesignRect(0, 0, 1, 1), result.GetBounds(document.Root));
    }

    [Fact]
    public void Layout_NegativeWidthRequest_ClampsToZero()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Label Text="Hi" WidthRequest="-20" HeightRequest="-5" HorizontalOptions="Start" VerticalOptions="Start" />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 100, 100);

        Assert.Equal(0, result.GetBounds(document.Root.Children[0].Children[0]).Width);
        Assert.Equal(0, result.GetBounds(document.Root.Children[0].Children[0]).Height);
    }

    [Fact]
    public void Layout_AppliesTranslationOffsetsToBoundsAndChildren()
    {
        XamlDocument document = LayoutPage.Parse("""
            <VerticalStackLayout>
                <Border TranslationX="15" TranslationY="25" Padding="5">
                    <Label Text="Moved" />
                </Border>
                <Label Text="Still" />
            </VerticalStackLayout>
            """);

        LayoutResult result = _engine.Layout(document, 300, 400);

        XamlElement stack = document.Root.Children[0];
        XamlElement border = stack.Children[0];
        Assert.Equal(new DesignRect(15, 25, 300, 35), result.GetBounds(border));
        Assert.Equal(new DesignRect(20, 30, 290, 25), result.GetBounds(border.Children[0]));
        Assert.Equal(new DesignRect(0, 35, 300, 25), result.GetBounds(stack.Children[1]));
    }

    [Fact]
    public void Layout_RealPage_HitTestFindsControls()
    {
        XamlDocument document = XamlDocument.Parse(TestFiles.SimplePage);
        LayoutResult result = _engine.Layout(document, 390, 844);

        XamlElement root = document.Root;
        XamlElement stack = root.Children[0];
        XamlElement label = stack.Children[0];
        XamlElement button = stack.Children[1];

        Assert.Equal(20, result.GetBounds(label).X);
        Assert.Same(label, result.HitTest(25, 25));
        Assert.Same(button, result.HitTest(25, 60));
        Assert.Same(stack, result.HitTest(2, 2));
    }
}
