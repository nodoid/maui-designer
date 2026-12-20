using MauiDesigner.Core.Properties;
using MauiDesigner.Core.Toolbox;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

public class ToolboxItemTests
{
    [Fact]
    public void Constructor_ValidatesRequiredArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new ToolboxItem(null!, "Display", "Cat", true, "g", false, 1, 1));
        Assert.Throws<ArgumentNullException>(() => new ToolboxItem("Type", null!, "Cat", true, "g", false, 1, 1));
        Assert.Throws<ArgumentNullException>(() => new ToolboxItem("Type", "Display", null!, true, "g", false, 1, 1));
    }

    [Fact]
    public void Constructor_UsesDefaultsForNullGlyphAndProperties()
    {
        ToolboxItem item = new("Type", "Display", "Cat", true, null!, true, 10, 20);

        Assert.Equal("Type", item.TypeName);
        Assert.Equal("Display", item.DisplayName);
        Assert.Equal("Cat", item.Category);
        Assert.True(item.IsCommon);
        Assert.Equal(string.Empty, item.Glyph);
        Assert.True(item.AcceptsChildren);
        Assert.Equal(10, item.DefaultWidth);
        Assert.Equal(20, item.DefaultHeight);
        Assert.Empty(item.DefaultProperties);
    }

    [Fact]
    public void Constructor_StoresDefaultProperties()
    {
        ToolboxItem item = new("Label", "Label", "Controls", false, "A", false, 10, 20, new Dictionary<string, string> { ["Text"] = "Hi" });
        Assert.Equal("Hi", item.DefaultProperties["Text"]);
    }
}

public class ToolboxCatalogTests
{
    [Fact]
    public void Catalog_ContainsOnlyMauiControls()
    {
        Assert.NotEmpty(ToolboxCatalog.Items);
        Assert.Contains("Label", ToolboxCatalog.Items.Select(i => i.TypeName));
        Assert.Contains("ContentPage", ToolboxCatalog.Items.Select(i => i.TypeName));
        Assert.DoesNotContain("Window", ToolboxCatalog.Items.Select(i => i.TypeName));
        Assert.DoesNotContain("NavigationView", ToolboxCatalog.Items.Select(i => i.TypeName));
        Assert.Equal(["Layouts", "Controls", "Input", "Collections", "Shapes", "Navigation"], ToolboxCatalog.Categories.ToArray());
        Assert.NotEmpty(ToolboxCatalog.CommonItems);
        Assert.All(ToolboxCatalog.CommonItems, item => Assert.True(item.IsCommon));
    }

    [Fact]
    public void Catalog_TypeNamesAreUniqueAndCategoriesRegistered()
    {
        Assert.Equal(ToolboxCatalog.Items.Count, ToolboxCatalog.Items.Select(i => i.TypeName).Distinct().Count());
        Assert.All(ToolboxCatalog.Items, item => Assert.Contains(item.Category, ToolboxCatalog.Categories));
    }

    [Fact]
    public void Find_HandlesNullEmptyMissingAndFound()
    {
        Assert.Null(ToolboxCatalog.Find(null!));
        Assert.Null(ToolboxCatalog.Find(string.Empty));
        Assert.Null(ToolboxCatalog.Find("NotAControl"));
        Assert.Equal("Label", ToolboxCatalog.Find("Label")!.TypeName);
    }

    [Fact]
    public void CreateElement_Throws_ForUnknownControl()
    {
        Assert.Throws<ArgumentException>(() => ToolboxCatalog.CreateElement("NotAControl"));
    }

    [Fact]
    public void CreateElement_AppliesDefaultsAndNamespace()
    {
        XamlElement label = ToolboxCatalog.CreateElement("Label");
        Assert.Equal("Label", label.LocalName);
        Assert.Equal(XamlNamespaces.Maui, label.NamespaceUri);
        Assert.Equal("Label", label.GetAttribute("Text"));

        XamlElement page = ToolboxCatalog.CreateElement("ContentPage");
        Assert.Equal("ContentPage", page.LocalName);
        Assert.Empty(page.Attributes);
    }
}

public class PropertyCatalogTests
{
    [Fact]
    public void GetProperties_UnknownType_ReturnsCommonAndLayout()
    {
        IReadOnlyList<PropertyDescriptor> properties = PropertyCatalog.GetProperties("Unknown");

        Assert.Contains(properties, p => p.Name == "WidthRequest");
        Assert.Contains(properties, p => p.Name == "Padding");
        Assert.Equal(properties.Count, properties.Select(p => p.Name).Distinct().Count());
    }

    [Fact]
    public void GetProperties_ReplacesDuplicateLayoutPropertyWithSpecific()
    {
        PropertyDescriptor buttonPadding = PropertyCatalog.GetProperties("Button").Single(p => p.Name == "Padding");
        Assert.Equal("8,4", buttonPadding.DefaultValue);

        PropertyDescriptor labelText = PropertyCatalog.GetProperties("Label").Single(p => p.Name == "Text");
        Assert.Equal("Label", labelText.DefaultValue);
        Assert.Equal(PropertyKind.String, labelText.Kind);
    }

    [Fact]
    public void GetProperty_FindsOrReturnsNull()
    {
        Assert.NotNull(PropertyCatalog.GetProperty("Label", "Text"));
        Assert.Null(PropertyCatalog.GetProperty("Label", "Missing"));
    }

    [Fact]
    public void Validate_Throws_WhenDescriptorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => PropertyCatalog.Validate(null!, "x"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_EmptyValue_IsAlwaysAllowed(string? value)
    {
        Assert.Null(PropertyCatalog.Validate(new PropertyDescriptor("Text", PropertyKind.Number, "", "Cat"), value));
    }

    [Theory]
    [InlineData("12", true)]
    [InlineData("-3.5", true)]
    [InlineData("abc", false)]
    public void Validate_Number(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("N", PropertyKind.Number, "", "Cat");
        Assert.Equal(valid ? null : $"'{value}' is not a number.", PropertyCatalog.Validate(descriptor, value));
    }

    [Theory]
    [InlineData("True", true)]
    [InlineData("false", true)]
    [InlineData("maybe", false)]
    public void Validate_Bool(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("B", PropertyKind.Bool, "", "Cat");
        Assert.Equal(valid ? null : $"'{value}' is not True or False.", PropertyCatalog.Validate(descriptor, value));
    }

    [Theory]
    [InlineData("{Binding IsBusy}", true)]
    [InlineData("  {Binding Path=IsBusy}  ", true)]
    [InlineData("{Binding IsBusy", false)]
    public void Validate_IsBool_AllowsBindingExpression(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("IsVisible", PropertyKind.Bool, "", "Cat");
        Assert.Equal(valid ? null : $"'{value}' is not True or False.", PropertyCatalog.Validate(descriptor, value));
    }

    [Theory]
    [InlineData("{Binding Progress}", true, null)]
    [InlineData("0", true, null)]
    [InlineData("1", true, null)]
    [InlineData("0.5", true, null)]
    [InlineData("-0.1", false, "'-0.1' is not a number between 0 and 1.")]
    [InlineData("1.1", false, "'1.1' is not a number between 0 and 1.")]
    [InlineData("abc", false, "'abc' is not a number.")]
    public void Validate_Progress_AllowsBindingOrNumberBetweenZeroAndOne(string value, bool valid, string? expected)
    {
        PropertyDescriptor descriptor = new("Progress", PropertyKind.Number, "0.5", "Behavior");
        Assert.Equal(valid ? null : expected, PropertyCatalog.Validate(descriptor, value));
    }

    [Fact]
    public void Validate_AnyProperty_AllowsBindingExpression()
    {
        PropertyDescriptor number = new("WidthRequest", PropertyKind.Number, "", "Cat");
        PropertyDescriptor color = new("BackgroundColor", PropertyKind.Color, "", "Cat");
        Assert.Null(PropertyCatalog.Validate(number, "{Binding Width}"));
        Assert.Null(PropertyCatalog.Validate(color, "{Binding Background}"));
        Assert.Equal("'{Binding Width' is not a number.", PropertyCatalog.Validate(number, "{Binding Width"));
    }

    [Theory]
    [InlineData("Center", true)]
    [InlineData("center", true)]
    [InlineData("Middle", false)]
    public void Validate_Enum(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("E", PropertyKind.Enum, "", "Cat", ["Start", "Center", "End"]);
        string? error = PropertyCatalog.Validate(descriptor, value);
        Assert.Equal(valid ? null : $"'{value}' is not one of: Start, Center, End.", error);
    }

    [Fact]
    public void Validate_Enum_WithNoValues_ReportsEmptyList()
    {
        PropertyDescriptor descriptor = new("E", PropertyKind.Enum, "", "Cat");
        Assert.Equal("'X' is not one of: .", PropertyCatalog.Validate(descriptor, "X"));
    }

    [Theory]
    [InlineData("Red", true)]
    [InlineData("cornflowerblue", true)]
    [InlineData("#fff", true)]
    [InlineData("#ffff", true)]
    [InlineData("#ffffff", true)]
    [InlineData("#ffffffff", true)]
    [InlineData("#ff", false)]
    [InlineData("#fffff", false)]
    [InlineData("#fffffff", false)]
    [InlineData("#fffffffff", false)]
    [InlineData("#ggg", false)]
    [InlineData("NotAColor", false)]
    [InlineData("Red Blue", false)]
    public void Validate_Color(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("C", PropertyKind.Color, "", "Cat");
        Assert.Equal(valid ? null : $"'{value}' is not a color name or hex value.", PropertyCatalog.Validate(descriptor, value));
    }

    [Theory]
    [InlineData("10", true)]
    [InlineData("10, 20", true)]
    [InlineData("1,2,3,4", true)]
    [InlineData("1,2,3,4,5", false)]
    [InlineData("1,2,3", false)]
    [InlineData("a", false)]
    [InlineData("1,b", false)]
    public void Validate_Thickness(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("T", PropertyKind.Thickness, "", "Cat");
        Assert.Equal(valid ? null : $"'{value}' is not 1, 2, or 4 numbers.", PropertyCatalog.Validate(descriptor, value));
    }

    [Theory]
    [InlineData("Auto", true)]
    [InlineData("auto", true)]
    [InlineData("*", true)]
    [InlineData("2*", true)]
    [InlineData("10", true)]
    [InlineData("x*", false)]
    [InlineData("abc", false)]
    public void Validate_GridLength(string value, bool valid)
    {
        PropertyDescriptor descriptor = new("G", PropertyKind.GridLength, "", "Cat");
        Assert.Equal(valid ? null : $"'{value}' is not Auto, a number, or a star size.", PropertyCatalog.Validate(descriptor, value));
    }

    [Theory]
    [InlineData(PropertyKind.String)]
    [InlineData(PropertyKind.ImageSource)]
    [InlineData(PropertyKind.Command)]
    public void Validate_StringLikeKinds_AcceptAnyValue(PropertyKind kind)
    {
        PropertyDescriptor descriptor = new("S", kind, "", "Cat");
        Assert.Null(PropertyCatalog.Validate(descriptor, "anything"));
    }

    [Fact]
    public void Catalog_CoversEveryToolboxControl()
    {
        foreach (ToolboxItem item in ToolboxCatalog.Items)
        {
            IReadOnlyList<PropertyDescriptor> properties = PropertyCatalog.GetProperties(item.TypeName);
            Assert.Contains(properties, p => p.Name == "WidthRequest");
            Assert.Contains(properties, p => p.Name == "BindingContext");
            Assert.Contains(properties, p => p.Name == "Resources");
        }
    }

    [Fact]
    public void GetProperties_BasePage_HasBindingContextAndResources()
    {
        IReadOnlyList<PropertyDescriptor> properties = PropertyCatalog.GetProperties("ContentPage");
        Assert.Contains(properties, p => p.Name == "BindingContext" && p.Kind == PropertyKind.String);
        Assert.Contains(properties, p => p.Name == "Resources" && p.Kind == PropertyKind.String);
    }
}
