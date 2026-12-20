using System.Globalization;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Layout;

/// <summary>Computes design-time bounds for MAUI layouts without a device.</summary>
public sealed class LayoutEngine
{
    private enum ArrangeMode
    {
        Fill,
        VerticalStack,
        HorizontalStack,
        GridCell,
    }

    public LayoutResult Layout(XamlDocument document, double viewportWidth, double viewportHeight)
    {
        ArgumentNullException.ThrowIfNull(document);
        double width = Math.Max(1, viewportWidth);
        double height = Math.Max(1, viewportHeight);
        Dictionary<XamlElement, DesignRect> bounds = [];
        DesignRect viewport = new(0, 0, width, height);
        Arrange(document.Root, viewport, ArrangeMode.Fill, bounds, isRoot: true);
        return new LayoutResult(bounds, width, height);
    }

    private void Arrange(XamlElement element, DesignRect slot, ArrangeMode mode, Dictionary<XamlElement, DesignRect> bounds, bool isRoot = false)
    {
        Thickness margin = Thickness.Parse(element.GetAttribute("Margin"));
        DesignRect content = slot.Deflate(margin);
        (double desiredWidth, double desiredHeight) = Measure(element, content.Width, content.Height);
        double? widthRequest = element.GetDouble("WidthRequest");
        double? heightRequest = element.GetDouble("HeightRequest");
        string horizontalOptions = element.GetAttribute("HorizontalOptions") ?? "Fill";
        string verticalOptions = element.GetAttribute("VerticalOptions") ?? "Fill";

        DesignRect rect;
        if (isRoot)
        {
            rect = slot;
        }
        else
        {
            double width;
            double height;
            switch (mode)
            {
                case ArrangeMode.VerticalStack:
                    width = widthRequest ?? (IsFill(horizontalOptions) ? content.Width : Math.Min(desiredWidth, content.Width));
                    height = heightRequest ?? desiredHeight;
                    break;
                case ArrangeMode.HorizontalStack:
                    width = widthRequest ?? desiredWidth;
                    height = heightRequest ?? (IsFill(verticalOptions) ? content.Height : Math.Min(desiredHeight, content.Height));
                    break;
                default:
                    width = widthRequest ?? (IsFill(horizontalOptions) ? content.Width : Math.Min(desiredWidth, content.Width));
                    height = heightRequest ?? (IsFill(verticalOptions) ? content.Height : Math.Min(desiredHeight, content.Height));
                    break;
            }

            width = Math.Max(0, width);
            height = Math.Max(0, height);
            double x = Align(content.X, content.Width, width, horizontalOptions);
            double y = Align(content.Y, content.Height, height, verticalOptions);
            rect = new DesignRect(x, y, width, height);
        }

        double translationX = element.GetDouble("TranslationX") ?? 0;
        double translationY = element.GetDouble("TranslationY") ?? 0;
        if (translationX != 0 || translationY != 0)
        {
            rect = new DesignRect(rect.X + translationX, rect.Y + translationY, rect.Width, rect.Height);
        }

        bounds[element] = rect;
        ArrangeChildren(element, rect, bounds);
    }

    private void ArrangeChildren(XamlElement element, DesignRect rect, Dictionary<XamlElement, DesignRect> bounds)
    {
        List<XamlElement> children = element.Children.Where(c => !c.IsPropertyElement).ToList();
        string name = element.LocalName;

        if (name == "ContentPage")
        {
            Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
            DesignRect inner = rect.Deflate(padding);
            if (children.Count > 0)
            {
                Arrange(children[0], inner, ArrangeMode.Fill, bounds);
            }

            return;
        }

        if (name == "VerticalStackLayout" || (name == "StackLayout" && !IsHorizontal(element)))
        {
            ArrangeVerticalStack(element, children, rect, bounds);
            return;
        }

        if (name == "HorizontalStackLayout" || name == "StackLayout")
        {
            ArrangeHorizontalStack(element, children, rect, bounds);
            return;
        }

        switch (name)
        {
            case "Grid":
                ArrangeGrid(element, children, rect, bounds);
                break;
            case "AbsoluteLayout":
                ArrangeAbsolute(element, children, rect, bounds);
                break;
            case "FlexLayout":
                ArrangeFlex(element, children, rect, bounds);
                break;
            case "Border":
            case "Frame":
            case "ContentView":
            case "ScrollView":
            case "RefreshView":
            case "SwipeView":
            {
                Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
                DesignRect inner = rect.Deflate(padding);
                if (children.Count > 0)
                {
                    Arrange(children[0], inner, ArrangeMode.Fill, bounds);
                }

                break;
            }
            default:
                if (children.Count > 0)
                {
                    ArrangeVerticalStack(element, children, rect, bounds);
                }

                break;
        }
    }

    private void ArrangeVerticalStack(XamlElement element, List<XamlElement> children, DesignRect rect, Dictionary<XamlElement, DesignRect> bounds)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        DesignRect inner = rect.Deflate(padding);
        double spacing = element.GetDouble("Spacing") ?? 0;
        double y = inner.Y;
        foreach (XamlElement child in children)
        {
            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double _, double desiredHeight) = Measure(child, inner.Width, inner.Height);
            double childHeight = child.GetDouble("HeightRequest") ?? desiredHeight;
            DesignRect slot = new(inner.X, y, inner.Width, childHeight + margin.Vertical);
            Arrange(child, slot, ArrangeMode.VerticalStack, bounds);
            y += childHeight + margin.Vertical + spacing;
        }
    }

    private void ArrangeHorizontalStack(XamlElement element, List<XamlElement> children, DesignRect rect, Dictionary<XamlElement, DesignRect> bounds)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        DesignRect inner = rect.Deflate(padding);
        double spacing = element.GetDouble("Spacing") ?? 0;
        double x = inner.X;
        foreach (XamlElement child in children)
        {
            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double desiredWidth, double _) = Measure(child, inner.Width, inner.Height);
            double childWidth = child.GetDouble("WidthRequest") ?? desiredWidth;
            DesignRect slot = new(x, inner.Y, childWidth + margin.Horizontal, inner.Height);
            Arrange(child, slot, ArrangeMode.HorizontalStack, bounds);
            x += childWidth + margin.Horizontal + spacing;
        }
    }

    private void ArrangeGrid(XamlElement element, List<XamlElement> children, DesignRect rect, Dictionary<XamlElement, DesignRect> bounds)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        DesignRect inner = rect.Deflate(padding);
        List<GridLength> rows = ParseDefinitions(element.GetAttribute("RowDefinitions"));
        List<GridLength> columns = ParseDefinitions(element.GetAttribute("ColumnDefinitions"));
        double rowSpacing = element.GetDouble("RowSpacing") ?? 0;
        double columnSpacing = element.GetDouble("ColumnSpacing") ?? 0;

        double[] rowHeights = new double[rows.Count];
        double[] columnWidths = new double[columns.Count];
        for (int r = 0; r < rows.Count; r++)
        {
            rowHeights[r] = rows[r].Unit == GridLengthUnit.Absolute
                ? rows[r].Value
                : MaxChildHeightInRow(children, r, inner.Width, inner.Height);
        }

        for (int c = 0; c < columns.Count; c++)
        {
            columnWidths[c] = columns[c].Unit == GridLengthUnit.Absolute
                ? columns[c].Value
                : MaxChildWidthInColumn(children, c, inner.Width, inner.Height);
        }

        DistributeStar(rows, rowHeights, inner.Height - rowSpacing * (rows.Count - 1));
        DistributeStar(columns, columnWidths, inner.Width - columnSpacing * (columns.Count - 1));
        double[] rowPositions = Positions(rowHeights, inner.Y, rowSpacing);
        double[] columnPositions = Positions(columnWidths, inner.X, columnSpacing);

        foreach (XamlElement child in children)
        {
            int row = Math.Clamp(child.GetInt("Grid.Row", 0), 0, rows.Count - 1);
            int column = Math.Clamp(child.GetInt("Grid.Column", 0), 0, columns.Count - 1);
            int rowSpan = Math.Clamp(child.GetInt("Grid.RowSpan", 1), 1, rows.Count - row);
            int columnSpan = Math.Clamp(child.GetInt("Grid.ColumnSpan", 1), 1, columns.Count - column);
            double width = Sum(columnWidths, column, columnSpan) + columnSpacing * (columnSpan - 1);
            double height = Sum(rowHeights, row, rowSpan) + rowSpacing * (rowSpan - 1);
            Arrange(child, new DesignRect(columnPositions[column], rowPositions[row], width, height), ArrangeMode.GridCell, bounds);
        }
    }

    private void ArrangeAbsolute(XamlElement element, List<XamlElement> children, DesignRect rect, Dictionary<XamlElement, DesignRect> bounds)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        DesignRect inner = rect.Deflate(padding);
        foreach (XamlElement child in children)
        {
            string boundsValue = child.GetAttribute("AbsoluteLayout.LayoutBounds") ?? child.GetAttribute("LayoutBounds") ?? "0,0,Auto,Auto";
            string flagsValue = child.GetAttribute("AbsoluteLayout.LayoutFlags") ?? child.GetAttribute("LayoutFlags") ?? "None";
            string[] parts = boundsValue.Split(',', StringSplitOptions.TrimEntries);
            double x = ParseBound(parts, 0, 0);
            double y = ParseBound(parts, 1, 0);
            double width = ParseBound(parts, 2, -1);
            double height = ParseBound(parts, 3, -1);

            bool xProportional = HasFlag(flagsValue, "XProportional") || HasFlag(flagsValue, "PositionProportional") || HasFlag(flagsValue, "All");
            bool yProportional = HasFlag(flagsValue, "YProportional") || HasFlag(flagsValue, "PositionProportional") || HasFlag(flagsValue, "All");
            bool widthProportional = HasFlag(flagsValue, "WidthProportional") || HasFlag(flagsValue, "SizeProportional") || HasFlag(flagsValue, "All");
            bool heightProportional = HasFlag(flagsValue, "HeightProportional") || HasFlag(flagsValue, "SizeProportional") || HasFlag(flagsValue, "All");

            (double desiredWidth, double desiredHeight) = Measure(child, inner.Width, inner.Height);
            width = width < 0 ? desiredWidth : widthProportional ? width * inner.Width : width;
            height = height < 0 ? desiredHeight : heightProportional ? height * inner.Height : height;
            x = xProportional ? x * inner.Width : x;
            y = yProportional ? y * inner.Height : y;
            Arrange(child, new DesignRect(inner.X + x, inner.Y + y, width, height), ArrangeMode.Fill, bounds);
        }
    }

    private void ArrangeFlex(XamlElement element, List<XamlElement> children, DesignRect rect, Dictionary<XamlElement, DesignRect> bounds)
    {
        string direction = element.GetAttribute("Direction") ?? "Row";
        if (direction is "Column" or "ColumnReverse")
        {
            ArrangeVerticalStack(element, children, rect, bounds);
            return;
        }

        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        DesignRect inner = rect.Deflate(padding);
        bool wrap = !string.Equals(element.GetAttribute("Wrap") ?? "NoWrap", "NoWrap", StringComparison.OrdinalIgnoreCase);
        double x = inner.X;
        double y = inner.Y;
        double rowHeight = 0;
        foreach (XamlElement child in children)
        {
            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double desiredWidth, double desiredHeight) = Measure(child, inner.Width, inner.Height);
            double childWidth = child.GetDouble("WidthRequest") ?? desiredWidth;
            double childHeight = child.GetDouble("HeightRequest") ?? desiredHeight;
            if (wrap && x > inner.X && x + childWidth + margin.Horizontal > inner.Right)
            {
                x = inner.X;
                y += rowHeight;
                rowHeight = 0;
            }

            Arrange(child, new DesignRect(x, y, childWidth + margin.Horizontal, childHeight + margin.Vertical), ArrangeMode.Fill, bounds);
            x += childWidth + margin.Horizontal;
            rowHeight = Math.Max(rowHeight, childHeight + margin.Vertical);
        }
    }

    private (double Width, double Height) Measure(XamlElement element, double availableWidth, double availableHeight)
    {
        double? widthRequest = element.GetDouble("WidthRequest");
        double? heightRequest = element.GetDouble("HeightRequest");
        if (widthRequest.HasValue && heightRequest.HasValue)
        {
            return (widthRequest.Value, heightRequest.Value);
        }

        (double width, double height) = MeasureCore(element, availableWidth, availableHeight);
        return (widthRequest ?? width, heightRequest ?? height);
    }

    private (double Width, double Height) MeasureCore(XamlElement element, double availableWidth, double availableHeight)
    {
        string name = element.LocalName;
        if (name is "ContentPage" or "TabbedPage" or "FlyoutPage" or "NavigationPage" or "Shell")
        {
            return (availableWidth, availableHeight);
        }

        if (name == "VerticalStackLayout" || (name == "StackLayout" && !IsHorizontal(element)))
        {
            return MeasureVerticalStack(element, availableWidth, availableHeight);
        }

        if (name == "HorizontalStackLayout" || name == "StackLayout")
        {
            return MeasureHorizontalStack(element, availableWidth, availableHeight);
        }

        switch (name)
        {
            case "Grid":
                return MeasureGrid(element, availableWidth, availableHeight);
            case "AbsoluteLayout":
            case "FlexLayout":
            case "Border":
            case "Frame":
            case "ContentView":
            case "ScrollView":
            case "RefreshView":
            case "SwipeView":
                return MeasureContainer(element, availableWidth, availableHeight);
            default:
                return MeasureLeaf(element, availableWidth);
        }
    }

    private (double Width, double Height) MeasureVerticalStack(XamlElement element, double availableWidth, double availableHeight)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        double spacing = element.GetDouble("Spacing") ?? 0;
        double width = 0;
        double height = padding.Vertical;
        int count = 0;
        foreach (XamlElement child in element.Children.Where(c => !c.IsPropertyElement))
        {
            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double childWidth, double childHeight) = Measure(child, Math.Max(0, availableWidth - padding.Horizontal), availableHeight);
            width = Math.Max(width, childWidth + margin.Horizontal);
            height += childHeight + margin.Vertical;
            count++;
        }

        if (count == 0)
        {
            return (Math.Min(availableWidth, 100), 60);
        }

        if (count > 1)
        {
            height += spacing * (count - 1);
        }

        return (width + padding.Horizontal, height);
    }

    private (double Width, double Height) MeasureHorizontalStack(XamlElement element, double availableWidth, double availableHeight)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        double spacing = element.GetDouble("Spacing") ?? 0;
        double width = padding.Horizontal;
        double height = 0;
        int count = 0;
        foreach (XamlElement child in element.Children.Where(c => !c.IsPropertyElement))
        {
            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double childWidth, double childHeight) = Measure(child, availableWidth, Math.Max(0, availableHeight - padding.Vertical));
            width += childWidth + margin.Horizontal;
            height = Math.Max(height, childHeight + margin.Vertical);
            count++;
        }

        if (count == 0)
        {
            return (Math.Min(availableWidth, 100), 60);
        }

        if (count > 1)
        {
            width += spacing * (count - 1);
        }

        return (width, height + padding.Vertical);
    }

    private (double Width, double Height) MeasureGrid(XamlElement element, double availableWidth, double availableHeight)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        double innerWidth = Math.Max(0, availableWidth - padding.Horizontal);
        double innerHeight = Math.Max(0, availableHeight - padding.Vertical);
        List<XamlElement> children = element.Children.Where(c => !c.IsPropertyElement).ToList();
        if (children.Count == 0)
        {
            return (Math.Min(availableWidth, 100), 60);
        }

        List<GridLength> rows = ParseDefinitions(element.GetAttribute("RowDefinitions"));
        List<GridLength> columns = ParseDefinitions(element.GetAttribute("ColumnDefinitions"));
        double rowSpacing = element.GetDouble("RowSpacing") ?? 0;
        double columnSpacing = element.GetDouble("ColumnSpacing") ?? 0;
        double height = padding.Vertical + rowSpacing * (rows.Count - 1);
        double width = padding.Horizontal + columnSpacing * (columns.Count - 1);

        for (int r = 0; r < rows.Count; r++)
        {
            height += rows[r].Unit == GridLengthUnit.Absolute
                ? rows[r].Value
                : MaxChildHeightInRow(children, r, innerWidth, innerHeight);
        }

        for (int c = 0; c < columns.Count; c++)
        {
            width += columns[c].Unit == GridLengthUnit.Absolute
                ? columns[c].Value
                : MaxChildWidthInColumn(children, c, innerWidth, innerHeight);
        }

        return (width, height);
    }

    private (double Width, double Height) MeasureContainer(XamlElement element, double availableWidth, double availableHeight)
    {
        Thickness padding = Thickness.Parse(element.GetAttribute("Padding"));
        XamlElement? child = element.Children.FirstOrDefault(c => !c.IsPropertyElement);
        if (child is null)
        {
            return (Math.Min(availableWidth, 100), 60);
        }

        Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
        (double childWidth, double childHeight) = Measure(
            child,
            Math.Max(0, availableWidth - padding.Horizontal - margin.Horizontal),
            Math.Max(0, availableHeight - padding.Vertical - margin.Vertical));
        return (childWidth + margin.Horizontal + padding.Horizontal, childHeight + margin.Vertical + padding.Vertical);
    }

    private static (double Width, double Height) MeasureLeaf(XamlElement element, double availableWidth)
    {
        switch (element.LocalName)
        {
            case "Label":
            {
                string text = element.GetAttribute("Text") ?? element.Text ?? string.Empty;
                double fontSize = element.GetDouble("FontSize") ?? 14;
                int lines = Math.Max(1, text.Split('\n').Length);
                double width = Math.Min(availableWidth, Math.Max(20, text.Length * fontSize * 0.6 + 8));
                double height = lines * fontSize * 1.5 + 4;
                return (width, height);
            }
            case "Button":
            {
                string text = element.GetAttribute("Text") ?? "Button";
                double fontSize = element.GetDouble("FontSize") ?? 14;
                return (Math.Max(88, text.Length * fontSize * 0.6 + 24), 40);
            }
            case "Entry":
            case "SearchBar":
            case "Picker":
            case "DatePicker":
            case "TimePicker":
                return (200, 40);
            case "Editor":
                return (200, 80);
            case "Stepper":
                return (100, 32);
            case "Slider":
                return (200, 32);
            case "Switch":
                return (50, 32);
            case "CheckBox":
                return (32, 32);
            case "RadioButton":
                return (120, 32);
            case "ActivityIndicator":
                return (32, 32);
            case "ProgressBar":
                return (200, 8);
            case "BoxView":
                return (40, 40);
            case "Image":
            case "ImageButton":
                return (100, 100);
            case "WebView":
            case "GraphicsView":
            case "CollectionView":
            case "ListView":
            case "CarouselView":
                return (300, 200);
            case "IndicatorView":
                return (100, 20);
            case "Rectangle":
            case "Ellipse":
            case "RoundRectangle":
                return (100, 60);
            case "Line":
                return (100, 1);
            case "Path":
            case "Polygon":
            case "Polyline":
                return (100, 80);
            default:
                return (100, 40);
        }
    }

    private double MaxChildHeightInRow(List<XamlElement> children, int row, double availableWidth, double availableHeight)
    {
        double max = 0;
        foreach (XamlElement child in children)
        {
            if (child.GetInt("Grid.Row", 0) != row || child.GetInt("Grid.RowSpan", 1) > 1)
            {
                continue;
            }

            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double _, double height) = Measure(child, availableWidth, availableHeight);
            max = Math.Max(max, height + margin.Vertical);
        }

        return max;
    }

    private double MaxChildWidthInColumn(List<XamlElement> children, int column, double availableWidth, double availableHeight)
    {
        double max = 0;
        foreach (XamlElement child in children)
        {
            if (child.GetInt("Grid.Column", 0) != column || child.GetInt("Grid.ColumnSpan", 1) > 1)
            {
                continue;
            }

            Thickness margin = Thickness.Parse(child.GetAttribute("Margin"));
            (double width, double _) = Measure(child, availableWidth, availableHeight);
            max = Math.Max(max, width + margin.Horizontal);
        }

        return max;
    }

    private static void DistributeStar(List<GridLength> definitions, double[] sizes, double available)
    {
        double fixedSize = 0;
        double starTotal = 0;
        for (int i = 0; i < definitions.Count; i++)
        {
            if (definitions[i].Unit == GridLengthUnit.Star)
            {
                starTotal += definitions[i].Value;
            }
            else
            {
                fixedSize += sizes[i];
            }
        }

        if (starTotal <= 0)
        {
            return;
        }

        double remaining = Math.Max(0, available - fixedSize);
        for (int i = 0; i < definitions.Count; i++)
        {
            if (definitions[i].Unit == GridLengthUnit.Star)
            {
                sizes[i] = remaining * (definitions[i].Value / starTotal);
            }
        }
    }

    private static double[] Positions(double[] sizes, double start, double spacing)
    {
        double[] positions = new double[sizes.Length];
        double current = start;
        for (int i = 0; i < sizes.Length; i++)
        {
            positions[i] = current;
            current += sizes[i] + spacing;
        }

        return positions;
    }

    private static double Sum(double[] sizes, int start, int count)
    {
        double total = 0;
        for (int i = start; i < start + count && i < sizes.Length; i++)
        {
            total += sizes[i];
        }

        return total;
    }

    private static List<GridLength> ParseDefinitions(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [new GridLength(1, GridLengthUnit.Star)];
        }

        List<GridLength> definitions = value
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(GridLength.Parse)
            .ToList();
        return definitions.Count == 0 ? [new GridLength(1, GridLengthUnit.Star)] : definitions;
    }

    private static double ParseBound(string[] parts, int index, double fallback)
    {
        if (index >= parts.Length)
        {
            return fallback;
        }

        string part = parts[index].Trim();
        if (part.Length == 0 || part.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return fallback;
        }

        return double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : fallback;
    }

    private static bool HasFlag(string flags, string flag)
    {
        return flags.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Any(f => string.Equals(f, flag, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsHorizontal(XamlElement element)
    {
        return string.Equals(element.GetAttribute("Orientation"), "Horizontal", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFill(string options)
    {
        return string.Equals(options, "Fill", StringComparison.OrdinalIgnoreCase);
    }

    private static double Align(double start, double available, double size, string options)
    {
        if (string.Equals(options, "Center", StringComparison.OrdinalIgnoreCase))
        {
            return start + (available - size) / 2;
        }

        if (string.Equals(options, "End", StringComparison.OrdinalIgnoreCase))
        {
            return start + available - size;
        }

        return start;
    }
}
