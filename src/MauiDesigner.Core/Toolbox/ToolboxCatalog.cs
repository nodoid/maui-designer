using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Toolbox;

/// <summary>The built-in .NET MAUI toolbox. Only MAUI controls are listed.</summary>
public static class ToolboxCatalog
{
    private static readonly ToolboxItem[] _items =
    [
        // Layouts
        Item("VerticalStackLayout", "Vertical Stack Layout", "Layouts", true, "☰", true, 300, 200, ("Spacing", "10")),
        Item("HorizontalStackLayout", "Horizontal Stack Layout", "Layouts", true, "⇄", true, 300, 60, ("Spacing", "10")),
        Item("Grid", "Grid", "Layouts", true, "▦", true, 300, 200),
        Item("AbsoluteLayout", "Absolute Layout", "Layouts", false, "⌖", true, 300, 200),
        Item("FlexLayout", "Flex Layout", "Layouts", false, "≡", true, 300, 120, ("Wrap", "Wrap")),
        Item("ScrollView", "Scroll View", "Layouts", true, "⇅", true, 300, 200),
        Item("Border", "Border", "Layouts", true, "▢", true, 200, 100, ("Stroke", "Gray"), ("StrokeThickness", "1"), ("Padding", "8")),
        Item("ContentView", "Content View", "Layouts", false, "◫", true, 200, 100),
        Item("Frame", "Frame", "Layouts", false, "▣", true, 200, 100, ("Padding", "10"), ("HasShadow", "False")),
        Item("StackLayout", "Stack Layout", "Layouts", false, "☰", true, 300, 200, ("Spacing", "10")),

        // Controls
        Item("Label", "Label", "Controls", true, "A", false, 120, 24, ("Text", "Label")),
        Item("Button", "Button", "Controls", true, "▭", false, 100, 40, ("Text", "Button")),
        Item("Image", "Image", "Controls", true, "🖼", false, 100, 100, ("Source", "image.png"), ("Aspect", "AspectFit")),
        Item("ImageButton", "Image Button", "Controls", false, "🖼", false, 48, 48, ("Source", "image.png")),
        Item("ActivityIndicator", "Activity Indicator", "Controls", true, "◌", false, 32, 32, ("IsRunning", "True")),
        Item("ProgressBar", "Progress Bar", "Controls", false, "▬", false, 200, 8, ("Progress", "0.5")),
        Item("BoxView", "Box View", "Controls", false, "■", false, 100, 100, ("Color", "CornflowerBlue")),
        Item("WebView", "Web View", "Controls", false, "🌐", false, 300, 200, ("Source", "https://learn.microsoft.com/dotnet/maui")),
        Item("GraphicsView", "Graphics View", "Controls", false, "✎", false, 300, 200),
        Item("RefreshView", "Refresh View", "Controls", false, "↻", true, 300, 200),
        Item("SwipeView", "Swipe View", "Controls", false, "⇹", true, 300, 80),
        Item("IndicatorView", "Indicator View", "Controls", false, "•••", false, 100, 20, ("Count", "3")),

        // Input
        Item("Entry", "Entry", "Input", true, "⌨", false, 200, 40, ("Placeholder", "Entry")),
        Item("Editor", "Editor", "Input", false, "▤", false, 200, 80, ("Placeholder", "Editor")),
        Item("SearchBar", "Search Bar", "Input", false, "🔍", false, 200, 40, ("Placeholder", "Search")),
        Item("CheckBox", "Check Box", "Input", true, "☑", false, 32, 32, ("IsChecked", "True")),
        Item("Switch", "Switch", "Input", true, "◐", false, 50, 32, ("IsToggled", "True")),
        Item("Slider", "Slider", "Input", true, "━", false, 200, 32, ("Value", "0.5")),
        Item("Stepper", "Stepper", "Input", false, "＋", false, 100, 32, ("Value", "0")),
        Item("Picker", "Picker", "Input", false, "▾", false, 200, 40, ("Title", "Picker")),
        Item("DatePicker", "Date Picker", "Input", false, "📅", false, 200, 40),
        Item("TimePicker", "Time Picker", "Input", false, "🕐", false, 200, 40),
        Item("RadioButton", "Radio Button", "Input", false, "◉", false, 120, 32, ("Content", "RadioButton")),

        // Collections
        Item("CollectionView", "Collection View", "Collections", true, "▤", false, 300, 200),
        Item("ListView", "List View", "Collections", false, "☷", false, 300, 200),
        Item("CarouselView", "Carousel View", "Collections", false, "◧", false, 300, 200),

        // Shapes
        Item("Rectangle", "Rectangle", "Shapes", false, "▭", false, 100, 60, ("Fill", "CornflowerBlue")),
        Item("Ellipse", "Ellipse", "Shapes", false, "◯", false, 80, 80, ("Fill", "CornflowerBlue")),
        Item("Line", "Line", "Shapes", false, "╱", false, 100, 1, ("X1", "0"), ("Y1", "0"), ("X2", "100"), ("Y2", "0"), ("Stroke", "Black")),
        Item("Path", "Path", "Shapes", false, "✒", false, 100, 80, ("Data", "M 0,0 L 100,0 L 50,80 Z"), ("Fill", "CornflowerBlue")),
        Item("Polygon", "Polygon", "Shapes", false, "⬠", false, 100, 80, ("Points", "0,0 100,0 50,80"), ("Fill", "CornflowerBlue")),
        Item("Polyline", "Polyline", "Shapes", false, "⌇", false, 100, 80, ("Points", "0,0 50,80 100,0"), ("Stroke", "Black")),
        Item("RoundRectangle", "Round Rectangle", "Shapes", false, "▢", false, 100, 60, ("CornerRadius", "12"), ("Fill", "CornflowerBlue")),

        // Navigation
        Item("ContentPage", "Content Page", "Navigation", false, "▯", true, 390, 844),
        Item("TabbedPage", "Tabbed Page", "Navigation", false, "▤", true, 390, 844),
        Item("FlyoutPage", "Flyout Page", "Navigation", false, "◧", true, 390, 844),
        Item("NavigationPage", "Navigation Page", "Navigation", false, "▷", true, 390, 844),
        Item("Shell", "Shell", "Navigation", false, "🐚", true, 390, 844),
    ];

    private static readonly IReadOnlyDictionary<string, ToolboxItem> _byType =
        _items.ToDictionary(item => item.TypeName, StringComparer.Ordinal);

    public static IReadOnlyList<ToolboxItem> Items => _items;

    public static IReadOnlyList<string> Categories { get; } =
        _items.Select(item => item.Category).Distinct(StringComparer.Ordinal).ToList();

    public static IReadOnlyList<ToolboxItem> CommonItems { get; } =
        _items.Where(item => item.IsCommon).ToList();

    public static ToolboxItem? Find(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
        {
            return null;
        }

        return _byType.TryGetValue(typeName, out ToolboxItem? item) ? item : null;
    }

    public static XamlElement CreateElement(string typeName)
    {
        ToolboxItem item = Find(typeName) ?? throw new ArgumentException($"Unknown MAUI control '{typeName}'.", nameof(typeName));
        XamlElement element = new(item.TypeName, XamlNamespaces.Maui);
        foreach (KeyValuePair<string, string> property in item.DefaultProperties)
        {
            element.SetAttribute(property.Key, property.Value);
        }

        return element;
    }

    private static ToolboxItem Item(
        string typeName,
        string displayName,
        string category,
        bool isCommon,
        string glyph,
        bool acceptsChildren,
        double defaultWidth,
        double defaultHeight,
        params (string Name, string Value)[] defaults)
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal);
        foreach ((string name, string value) in defaults)
        {
            properties[name] = value;
        }

        return new ToolboxItem(typeName, displayName, category, isCommon, glyph, acceptsChildren, defaultWidth, defaultHeight, properties);
    }
}
