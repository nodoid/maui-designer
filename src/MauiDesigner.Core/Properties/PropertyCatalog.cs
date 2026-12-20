using System.Globalization;

namespace MauiDesigner.Core.Properties;

/// <summary>Property metadata and validation for MAUI controls.</summary>
public static class PropertyCatalog
{
    private static readonly PropertyDescriptor[] _common =
    [
        P("WidthRequest", PropertyKind.Number, "", "Layout"),
        P("HeightRequest", PropertyKind.Number, "", "Layout"),
        P("MinimumWidthRequest", PropertyKind.Number, "", "Layout"),
        P("MaximumWidthRequest", PropertyKind.Number, "", "Layout"),
        P("MinimumHeightRequest", PropertyKind.Number, "", "Layout"),
        P("MaximumHeightRequest", PropertyKind.Number, "", "Layout"),
        P("Margin", PropertyKind.Thickness, "0", "Layout"),
        P("HorizontalOptions", PropertyKind.Enum, "Fill", "Layout", "Start", "Center", "End", "Fill"),
        P("VerticalOptions", PropertyKind.Enum, "Fill", "Layout", "Start", "Center", "End", "Fill"),
        P("IsVisible", PropertyKind.Bool, "True", "Appearance"),
        P("Opacity", PropertyKind.Number, "1", "Appearance"),
        P("BackgroundColor", PropertyKind.Color, "Transparent", "Appearance"),
        P("IsEnabled", PropertyKind.Bool, "True", "Behavior"),
        P("InputTransparent", PropertyKind.Bool, "False", "Behavior"),
        P("TranslationX", PropertyKind.Number, "0", "Transform"),
        P("TranslationY", PropertyKind.Number, "0", "Transform"),
        P("Rotation", PropertyKind.Number, "0", "Transform"),
        P("Scale", PropertyKind.Number, "1", "Transform"),
        P("ZIndex", PropertyKind.Number, "0", "Layout"),
        P("AutomationId", PropertyKind.String, "", "Misc"),
        P("BindingContext", PropertyKind.String, "", "Binding"),
        P("Resources", PropertyKind.String, "", "Resources"),
        P("FlowDirection", PropertyKind.Enum, "MatchParent", "Layout", "MatchParent", "LeftToRight", "RightToLeft"),
    ];

    private static readonly PropertyDescriptor[] _layout =
    [
        P("Padding", PropertyKind.Thickness, "0", "Layout"),
        P("Spacing", PropertyKind.Number, "0", "Layout"),
        P("Orientation", PropertyKind.Enum, "Vertical", "Layout", "Vertical", "Horizontal"),
        P("RowDefinitions", PropertyKind.String, "", "Grid"),
        P("ColumnDefinitions", PropertyKind.String, "", "Grid"),
        P("RowSpacing", PropertyKind.Number, "0", "Grid"),
        P("ColumnSpacing", PropertyKind.Number, "0", "Grid"),
        P("Grid.Row", PropertyKind.Number, "0", "Grid"),
        P("Grid.Column", PropertyKind.Number, "0", "Grid"),
        P("Grid.RowSpan", PropertyKind.Number, "1", "Grid"),
        P("Grid.ColumnSpan", PropertyKind.Number, "1", "Grid"),
        P("AbsoluteLayout.LayoutBounds", PropertyKind.String, "0,0,Auto,Auto", "Absolute Layout"),
        P("AbsoluteLayout.LayoutFlags", PropertyKind.Enum, "None", "Absolute Layout", "None", "All", "XProportional", "YProportional", "WidthProportional", "HeightProportional", "PositionProportional", "SizeProportional"),
        P("Wrap", PropertyKind.Enum, "NoWrap", "Flex Layout", "NoWrap", "Wrap", "WrapReverse"),
        P("JustifyContent", PropertyKind.Enum, "Start", "Flex Layout", "Start", "Center", "End", "SpaceBetween", "SpaceAround", "SpaceEvenly"),
        P("AlignItems", PropertyKind.Enum, "Stretch", "Flex Layout", "Start", "Center", "End", "Stretch"),
        P("AlignContent", PropertyKind.Enum, "Stretch", "Flex Layout", "Start", "Center", "End", "Stretch", "SpaceBetween", "SpaceAround", "SpaceEvenly"),
        P("Direction", PropertyKind.Enum, "Row", "Flex Layout", "Row", "RowReverse", "Column", "ColumnReverse"),
    ];

    private static readonly Dictionary<string, PropertyDescriptor[]> _specific = new(StringComparer.Ordinal)
    {
        ["Label"] =
        [
            P("Text", PropertyKind.String, "Label", "Content"),
            P("TextColor", PropertyKind.Color, "Black", "Appearance"),
            P("FontSize", PropertyKind.Number, "14", "Appearance"),
            P("FontAttributes", PropertyKind.Enum, "None", "Appearance", "None", "Bold", "Italic", "BoldItalic"),
            P("HorizontalTextAlignment", PropertyKind.Enum, "Start", "Alignment", "Start", "Center", "End", "Justify"),
            P("VerticalTextAlignment", PropertyKind.Enum, "Start", "Alignment", "Start", "Center", "End"),
            P("LineBreakMode", PropertyKind.Enum, "WordWrap", "Appearance", "NoWrap", "WordWrap", "CharacterWrap", "HeadTruncation", "TailTruncation", "MiddleTruncation"),
            P("MaxLines", PropertyKind.Number, "", "Appearance"),
            P("TextDecorations", PropertyKind.Enum, "None", "Appearance", "None", "Underline", "Strikethrough"),
        ],
        ["Button"] =
        [
            P("Text", PropertyKind.String, "Button", "Content"),
            P("TextColor", PropertyKind.Color, "White", "Appearance"),
            P("FontSize", PropertyKind.Number, "14", "Appearance"),
            P("FontAttributes", PropertyKind.Enum, "None", "Appearance", "None", "Bold", "Italic", "BoldItalic"),
            P("CornerRadius", PropertyKind.Number, "4", "Appearance"),
            P("Padding", PropertyKind.Thickness, "8,4", "Layout"),
            P("BorderColor", PropertyKind.Color, "Transparent", "Appearance"),
            P("BorderWidth", PropertyKind.Number, "0", "Appearance"),
            P("ImageSource", PropertyKind.ImageSource, "", "Content"),
            P("Command", PropertyKind.Command, "", "Commands"),
            P("CommandParameter", PropertyKind.String, "", "Commands"),
        ],
        ["Entry"] =
        [
            P("Text", PropertyKind.String, "", "Content"),
            P("Placeholder", PropertyKind.String, "Entry", "Content"),
            P("PlaceholderColor", PropertyKind.Color, "Gray", "Appearance"),
            P("TextColor", PropertyKind.Color, "Black", "Appearance"),
            P("FontSize", PropertyKind.Number, "14", "Appearance"),
            P("IsPassword", PropertyKind.Bool, "False", "Behavior"),
            P("MaxLength", PropertyKind.Number, "", "Behavior"),
            P("Keyboard", PropertyKind.Enum, "Default", "Behavior", "Default", "Chat", "Email", "Numeric", "Telephone", "Text", "Url"),
            P("ReturnType", PropertyKind.Enum, "Default", "Behavior", "Default", "Done", "Go", "Next", "Search", "Send"),
        ],
        ["Editor"] =
        [
            P("Text", PropertyKind.String, "", "Content"),
            P("Placeholder", PropertyKind.String, "Editor", "Content"),
            P("AutoSize", PropertyKind.Enum, "Disabled", "Behavior", "Disabled", "TextChanges"),
            P("MaxLength", PropertyKind.Number, "", "Behavior"),
        ],
        ["SearchBar"] =
        [
            P("Text", PropertyKind.String, "", "Content"),
            P("Placeholder", PropertyKind.String, "Search", "Content"),
            P("SearchCommand", PropertyKind.Command, "", "Commands"),
            P("SearchCommandParameter", PropertyKind.String, "", "Commands"),
        ],
        ["Image"] =
        [
            P("Source", PropertyKind.ImageSource, "image.png", "Content"),
            P("Aspect", PropertyKind.Enum, "AspectFit", "Appearance", "AspectFit", "AspectFill", "Fill", "None"),
            P("IsOpaque", PropertyKind.Bool, "False", "Appearance"),
        ],
        ["ImageButton"] =
        [
            P("Source", PropertyKind.ImageSource, "image.png", "Content"),
            P("Aspect", PropertyKind.Enum, "AspectFit", "Appearance", "AspectFit", "AspectFill", "Fill", "None"),
            P("CornerRadius", PropertyKind.Number, "0", "Appearance"),
            P("Padding", PropertyKind.Thickness, "0", "Layout"),
            P("Command", PropertyKind.Command, "", "Commands"),
            P("CommandParameter", PropertyKind.String, "", "Commands"),
        ],
        ["CheckBox"] =
        [
            P("IsChecked", PropertyKind.Bool, "True", "Behavior"),
            P("Color", PropertyKind.Color, "Black", "Appearance"),
        ],
        ["Switch"] =
        [
            P("IsToggled", PropertyKind.Bool, "True", "Behavior"),
            P("OnColor", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("ThumbColor", PropertyKind.Color, "White", "Appearance"),
        ],
        ["Slider"] =
        [
            P("Value", PropertyKind.Number, "0.5", "Behavior"),
            P("Minimum", PropertyKind.Number, "0", "Behavior"),
            P("Maximum", PropertyKind.Number, "1", "Behavior"),
            P("MinimumTrackColor", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("MaximumTrackColor", PropertyKind.Color, "LightGray", "Appearance"),
            P("ThumbColor", PropertyKind.Color, "CornflowerBlue", "Appearance"),
        ],
        ["Stepper"] =
        [
            P("Value", PropertyKind.Number, "0", "Behavior"),
            P("Minimum", PropertyKind.Number, "0", "Behavior"),
            P("Maximum", PropertyKind.Number, "100", "Behavior"),
            P("Increment", PropertyKind.Number, "1", "Behavior"),
        ],
        ["Picker"] =
        [
            P("Title", PropertyKind.String, "Picker", "Content"),
            P("SelectedIndex", PropertyKind.Number, "-1", "Behavior"),
            P("TextColor", PropertyKind.Color, "Black", "Appearance"),
        ],
        ["DatePicker"] =
        [
            P("Date", PropertyKind.String, "", "Content"),
            P("Format", PropertyKind.String, "D", "Appearance"),
            P("TextColor", PropertyKind.Color, "Black", "Appearance"),
        ],
        ["TimePicker"] =
        [
            P("Time", PropertyKind.String, "", "Content"),
            P("Format", PropertyKind.String, "t", "Appearance"),
            P("TextColor", PropertyKind.Color, "Black", "Appearance"),
        ],
        ["RadioButton"] =
        [
            P("Content", PropertyKind.String, "RadioButton", "Content"),
            P("IsChecked", PropertyKind.Bool, "False", "Behavior"),
            P("GroupName", PropertyKind.String, "", "Behavior"),
        ],
        ["ActivityIndicator"] =
        [
            P("IsRunning", PropertyKind.Bool, "True", "Behavior"),
            P("Color", PropertyKind.Color, "CornflowerBlue", "Appearance"),
        ],
        ["ProgressBar"] =
        [
            P("Progress", PropertyKind.Number, "0.5", "Behavior"),
            P("ProgressColor", PropertyKind.Color, "CornflowerBlue", "Appearance"),
        ],
        ["BoxView"] =
        [
            P("Color", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("CornerRadius", PropertyKind.Number, "0", "Appearance"),
        ],
        ["WebView"] =
        [
            P("Source", PropertyKind.String, "https://learn.microsoft.com/dotnet/maui", "Content"),
        ],
        ["GraphicsView"] =
        [
            P("Drawable", PropertyKind.String, "", "Content"),
        ],
        ["RefreshView"] =
        [
            P("IsRefreshing", PropertyKind.Bool, "False", "Behavior"),
            P("RefreshColor", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("Command", PropertyKind.Command, "", "Commands"),
            P("CommandParameter", PropertyKind.String, "", "Commands"),
        ],
        ["SwipeView"] =
        [
            P("Threshold", PropertyKind.Number, "100", "Behavior"),
        ],
        ["IndicatorView"] =
        [
            P("Count", PropertyKind.Number, "3", "Behavior"),
            P("Position", PropertyKind.Number, "0", "Behavior"),
            P("IndicatorColor", PropertyKind.Color, "Gray", "Appearance"),
            P("SelectedIndicatorColor", PropertyKind.Color, "CornflowerBlue", "Appearance"),
        ],
        ["CollectionView"] =
        [
            P("ItemsSource", PropertyKind.String, "", "Content"),
            P("SelectionMode", PropertyKind.Enum, "Single", "Behavior", "None", "Single", "Multiple"),
            P("RemainingItemsThreshold", PropertyKind.Number, "-1", "Behavior"),
            P("EmptyView", PropertyKind.String, "", "Content"),
        ],
        ["ListView"] =
        [
            P("ItemsSource", PropertyKind.String, "", "Content"),
            P("SelectionMode", PropertyKind.Enum, "Single", "Behavior", "None", "Single", "Multiple"),
            P("HasUnevenRows", PropertyKind.Bool, "False", "Appearance"),
        ],
        ["CarouselView"] =
        [
            P("ItemsSource", PropertyKind.String, "", "Content"),
            P("Position", PropertyKind.Number, "0", "Behavior"),
            P("Loop", PropertyKind.Bool, "True", "Behavior"),
        ],
        ["Rectangle"] = ShapeProperties("CornflowerBlue"),
        ["Ellipse"] = ShapeProperties("CornflowerBlue"),
        ["Path"] =
        [
            P("Data", PropertyKind.String, "M 0,0 L 100,0 L 50,80 Z", "Content"),
            P("Fill", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("Stroke", PropertyKind.Color, "Black", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
        ],
        ["Polygon"] =
        [
            P("Points", PropertyKind.String, "0,0 100,0 50,80", "Content"),
            P("Fill", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("Stroke", PropertyKind.Color, "Black", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
        ],
        ["Polyline"] =
        [
            P("Points", PropertyKind.String, "0,0 50,80 100,0", "Content"),
            P("Stroke", PropertyKind.Color, "Black", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
        ],
        ["RoundRectangle"] =
        [
            P("CornerRadius", PropertyKind.Number, "12", "Appearance"),
            P("Fill", PropertyKind.Color, "CornflowerBlue", "Appearance"),
            P("Stroke", PropertyKind.Color, "Black", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
        ],
        ["Line"] =
        [
            P("X1", PropertyKind.Number, "0", "Geometry"),
            P("Y1", PropertyKind.Number, "0", "Geometry"),
            P("X2", PropertyKind.Number, "100", "Geometry"),
            P("Y2", PropertyKind.Number, "0", "Geometry"),
            P("Stroke", PropertyKind.Color, "Black", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
        ],
        ["Border"] =
        [
            P("Stroke", PropertyKind.Color, "Gray", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
            P("StrokeShape", PropertyKind.String, "Rectangle", "Appearance"),
        ],
        ["Frame"] =
        [
            P("HasShadow", PropertyKind.Bool, "False", "Appearance"),
            P("CornerRadius", PropertyKind.Number, "4", "Appearance"),
            P("BorderColor", PropertyKind.Color, "Gray", "Appearance"),
        ],
        ["ScrollView"] =
        [
            P("Orientation", PropertyKind.Enum, "Vertical", "Layout", "Vertical", "Horizontal", "Both", "Neither"),
        ],
        ["ContentPage"] =
        [
            P("Title", PropertyKind.String, "Page", "Content"),
        ],
        ["TabbedPage"] =
        [
            P("Title", PropertyKind.String, "TabbedPage", "Content"),
        ],
        ["FlyoutPage"] =
        [
            P("Title", PropertyKind.String, "FlyoutPage", "Content"),
        ],
        ["NavigationPage"] =
        [
            P("Title", PropertyKind.String, "NavigationPage", "Content"),
        ],
        ["Shell"] =
        [
            P("Title", PropertyKind.String, "Shell", "Content"),
            P("FlyoutBehavior", PropertyKind.Enum, "Flyout", "Behavior", "Disabled", "Flyout", "Locked"),
        ],
    };

    private static readonly HashSet<string> _namedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        "Transparent", "Black", "White", "Gray", "LightGray", "DarkGray", "Red", "Green", "Blue",
        "Yellow", "Orange", "Purple", "Pink", "Brown", "Cyan", "Magenta", "Gold", "Silver",
        "CornflowerBlue", "DodgerBlue", "Tomato", "Teal", "Navy", "Olive", "Maroon", "Lime",
    };

    public static IReadOnlyList<PropertyDescriptor> GetProperties(string typeName)
    {
        List<PropertyDescriptor> result = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (PropertyDescriptor descriptor in _common.Concat(_layout))
        {
            if (seen.Add(descriptor.Name))
            {
                result.Add(descriptor);
            }
        }

        if (typeName is not null && _specific.TryGetValue(typeName, out PropertyDescriptor[]? specific))
        {
            foreach (PropertyDescriptor descriptor in specific)
            {
                if (seen.Add(descriptor.Name))
                {
                    result.Add(descriptor);
                }
                else
                {
                    int index = result.FindIndex(d => d.Name == descriptor.Name);
                    result[index] = descriptor;
                }
            }
        }

        return result;
    }

    public static PropertyDescriptor? GetProperty(string typeName, string name)
    {
        return GetProperties(typeName).FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.Ordinal));
    }

    public static string? Validate(PropertyDescriptor descriptor, string? value)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        if (IsBindingExpression(value))
        {
            return null;
        }

        switch (descriptor.Kind)
        {
            case PropertyKind.Number:
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                {
                    return $"'{value}' is not a number.";
                }
                if (string.Equals(descriptor.Name, "Progress", StringComparison.Ordinal) && (number < 0 || number > 1))
                {
                    return $"'{value}' is not a number between 0 and 1.";
                }
                return null;
            case PropertyKind.Bool:
                return bool.TryParse(value, out _) ? null : $"'{value}' is not True or False.";
            case PropertyKind.Enum:
                return descriptor.EnumValues is not null && descriptor.EnumValues.Contains(value, StringComparer.OrdinalIgnoreCase)
                    ? null
                    : $"'{value}' is not one of: {string.Join(", ", descriptor.EnumValues ?? [])}.";
            case PropertyKind.Color:
                return IsValidColor(value) ? null : $"'{value}' is not a color name or hex value.";
            case PropertyKind.Thickness:
                return IsValidThickness(value) ? null : $"'{value}' is not 1, 2, or 4 numbers.";
            case PropertyKind.GridLength:
                return IsValidGridLength(value) ? null : $"'{value}' is not Auto, a number, or a star size.";
            default:
                return null;
        }
    }

    private static bool IsBindingExpression(string value)
    {
        string trimmed = value.Trim();
        return trimmed.StartsWith("{Binding", StringComparison.Ordinal) && trimmed.EndsWith('}');
    }

    private static bool IsValidColor(string value)
    {
        string trimmed = value.Trim();
        if (trimmed.StartsWith('#'))
        {
            string hex = trimmed[1..];
            if (hex.Length is not (3 or 4 or 6 or 8))
            {
                return false;
            }

            return hex.All(Uri.IsHexDigit);
        }

        return _namedColors.Contains(trimmed);
    }

    private static bool IsValidThickness(string value)
    {
        string[] parts = value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is not (1 or 2 or 4))
        {
            return false;
        }

        return parts.All(p => double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out _));
    }

    private static bool IsValidGridLength(string value)
    {
        string trimmed = value.Trim();
        if (trimmed.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (trimmed.EndsWith('*'))
        {
            string number = trimmed[..^1];
            return number.Length == 0 || double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    private static PropertyDescriptor[] ShapeProperties(string fill)
    {
        return
        [
            P("Fill", PropertyKind.Color, fill, "Appearance"),
            P("Stroke", PropertyKind.Color, "Black", "Appearance"),
            P("StrokeThickness", PropertyKind.Number, "1", "Appearance"),
        ];
    }

    private static PropertyDescriptor P(string name, PropertyKind kind, string defaultValue, string category, params string[] enumValues)
    {
        return new PropertyDescriptor(name, kind, defaultValue, category, enumValues.Length == 0 ? null : enumValues);
    }
}
