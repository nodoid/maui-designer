using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Tests;

public class XamlAttributeTests
{
    [Fact]
    public void Constructor_Throws_WhenLocalNameIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new XamlAttribute("x", null!, "ns", "value"));
    }

    [Fact]
    public void Constructor_NormalizesNullArguments()
    {
        XamlAttribute attribute = new(null!, "Name", null, null!);

        Assert.Equal(string.Empty, attribute.Prefix);
        Assert.Equal("Name", attribute.LocalName);
        Assert.Null(attribute.NamespaceUri);
        Assert.Equal(string.Empty, attribute.Value);
        Assert.Equal("Name", attribute.QualifiedName);
        Assert.True(attribute.IsName);
    }

    [Fact]
    public void QualifiedName_IncludesPrefix()
    {
        XamlAttribute attribute = new("x", "Name", XamlNamespaces.Xaml, "Title");

        Assert.Equal("x:Name", attribute.QualifiedName);
        Assert.Equal(XamlNamespaces.Xaml, attribute.NamespaceUri);
    }

    [Fact]
    public void Clone_CopiesValuesAndIsIndependent()
    {
        XamlAttribute original = new("x", "Name", XamlNamespaces.Xaml, "Title");
        XamlAttribute clone = original.Clone();

        Assert.NotSame(original, clone);
        Assert.Equal(original.Prefix, clone.Prefix);
        Assert.Equal(original.LocalName, clone.LocalName);
        Assert.Equal(original.NamespaceUri, clone.NamespaceUri);
        Assert.Equal(original.Value, clone.Value);

        clone.Value = "Changed";
        Assert.Equal("Title", original.Value);
    }
}

public class XamlNodeTests
{
    [Fact]
    public void Text_NormalizesNullAndStoresValue()
    {
        XamlText text = new(null!);
        Assert.Equal(string.Empty, text.Value);
        Assert.Null(text.Parent);

        text.Value = "Hello";
        Assert.Equal("Hello", text.Value);
    }

    [Fact]
    public void Comment_NormalizesNullAndStoresValue()
    {
        XamlComment comment = new(null!);
        Assert.Equal(string.Empty, comment.Value);
        Assert.Null(comment.Parent);

        comment.Value = "note";
        Assert.Equal("note", comment.Value);
    }
}

public class XamlElementTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_Throws_WhenNameIsInvalid(string? name)
    {
        Assert.Throws<ArgumentException>(() => new XamlElement(name!));
    }

    [Fact]
    public void Constructor_UsesDefaultsAndNormalizesNulls()
    {
        XamlElement defaultElement = new("Label");
        Assert.Equal(XamlNamespaces.Maui, defaultElement.NamespaceUri);
        Assert.Equal(string.Empty, defaultElement.Prefix);
        Assert.Equal("Label", defaultElement.QualifiedName);
        Assert.False(defaultElement.IsPropertyElement);

        XamlElement prefixed = new("Label", null!, null!);
        Assert.Equal(string.Empty, prefixed.NamespaceUri);
        Assert.Equal(string.Empty, prefixed.Prefix);
        Assert.Equal("Label", prefixed.QualifiedName);

        XamlElement namespaced = new("RowDefinitions", XamlNamespaces.Maui, "Grid");
        Assert.Equal("Grid:RowDefinitions", namespaced.QualifiedName);
    }

    [Fact]
    public void PropertyElement_DetectedByDotInName()
    {
        XamlElement element = new("Grid.RowDefinitions");
        Assert.True(element.IsPropertyElement);
    }

    [Fact]
    public void Name_PrefersXName_ThenPlainName_AndSetterManagesAttributes()
    {
        XamlElement element = new("Label");
        Assert.Null(element.Name);

        element.AddAttribute(new XamlAttribute(string.Empty, "Name", XamlNamespaces.Maui, "Plain"));
        Assert.Equal("Plain", element.Name);

        element.SetAttribute("x:Name", "Prefixed");
        Assert.Equal("Prefixed", element.Name);

        element.Name = null;
        Assert.Null(element.Name);
        Assert.DoesNotContain(element.Attributes, a => a.IsName);

        element.Name = "NewName";
        Assert.Equal("NewName", element.Name);
        Assert.Contains(element.NamespaceDeclarations, n => n.Prefix == "x" && n.Uri == XamlNamespaces.Xaml);
    }

    [Fact]
    public void Name_NullSetter_WhenNoNameAttributes_DoesNothing()
    {
        XamlElement element = new("Label");
        element.Name = null;
        Assert.Empty(element.Attributes);
    }

    [Fact]
    public void Text_ConcatenatesTextNodes_AndSetterReplacesThem()
    {
        XamlElement element = new("Label");
        Assert.Null(element.Text);

        element.AddNode(new XamlText("Hello "));
        element.AddNode(new XamlText("World"));
        Assert.Equal("Hello World", element.Text);

        element.Text = "Replaced";
        Assert.Equal("Replaced", element.Text);
        Assert.Single(element.Nodes.OfType<XamlText>());

        element.Text = null;
        Assert.Null(element.Text);
        Assert.Empty(element.Nodes);

        element.AddNode(new XamlText("Keep"));
        element.Text = string.Empty;
        Assert.Null(element.Text);
    }

    [Fact]
    public void AddNamespaceDeclaration_IgnoresDuplicates()
    {
        XamlElement element = new("ContentPage");
        element.AddNamespaceDeclaration("x", XamlNamespaces.Xaml);
        element.AddNamespaceDeclaration("x", XamlNamespaces.Xaml);
        element.AddNamespaceDeclaration("x", "http://other");

        Assert.Equal(2, element.NamespaceDeclarations.Count);
    }

    [Fact]
    public void AddAttribute_Throws_WhenNull()
    {
        XamlElement element = new("Label");
        Assert.Throws<ArgumentNullException>(() => element.AddAttribute(null!));
    }

    [Fact]
    public void GetAttribute_ReturnsNull_ForNullOrEmptyName()
    {
        XamlElement element = new("Label");
        Assert.Null(element.GetAttribute(null!));
        Assert.Null(element.GetAttribute(string.Empty));
    }

    [Fact]
    public void GetAttribute_MatchesPlainAndPrefixedNames()
    {
        XamlElement element = new("Label");
        element.SetAttribute("Text", "Hello");
        element.SetAttribute("x:Name", "Title");

        Assert.Equal("Hello", element.GetAttribute("Text"));
        Assert.Equal("Title", element.GetAttribute("x:Name"));
        Assert.Null(element.GetAttribute("Missing"));
        Assert.Null(element.GetAttribute("y:Name"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetAttribute_Throws_WhenNameIsInvalid(string? name)
    {
        XamlElement element = new("Label");
        Assert.Throws<ArgumentException>(() => element.SetAttribute(name!, "value"));
    }

    [Fact]
    public void SetAttribute_NullValue_RemovesExistingOrDoesNothing()
    {
        XamlElement element = new("Label");
        element.SetAttribute("Text", "Hello");
        element.SetAttribute("Text", null);
        Assert.Null(element.GetAttribute("Text"));

        element.SetAttribute("Missing", null);
        Assert.Empty(element.Attributes);
    }

    [Fact]
    public void SetAttribute_UpdatesExistingValue()
    {
        XamlElement element = new("Label");
        element.SetAttribute("Text", "One");
        element.SetAttribute("Text", "Two");

        Assert.Single(element.Attributes);
        Assert.Equal("Two", element.GetAttribute("Text"));
    }

    [Fact]
    public void SetAttribute_WithXPrefix_AddsXNamespaceToRoot()
    {
        XamlElement root = new("ContentPage");
        XamlElement child = new("Label");
        root.AddChild(child);

        child.SetAttribute("x:Name", "Title");

        Assert.Contains(root.NamespaceDeclarations, n => n.Prefix == "x" && n.Uri == XamlNamespaces.Xaml);
        XamlAttribute attribute = Assert.Single(child.Attributes);
        Assert.Equal(XamlNamespaces.Xaml, attribute.NamespaceUri);
    }

    [Fact]
    public void SetAttribute_WithPrefixOnChild_ResolvesFromAncestor()
    {
        XamlElement root = new("ContentPage");
        root.AddNamespaceDeclaration("controls", "http://example.com/controls");
        root.AddNamespaceDeclaration("x", XamlNamespaces.Xaml);
        XamlElement child = new("Label");
        root.AddChild(child);

        child.SetAttribute("controls:Custom", "Value");
        child.SetAttribute("x:Name", "Title");

        Assert.Equal("Value", child.GetAttribute("controls:Custom"));
        XamlAttribute custom = child.Attributes.Single(a => a.LocalName == "Custom");
        Assert.Equal("http://example.com/controls", custom.NamespaceUri);

        XamlAttribute name = child.Attributes.Single(a => a.IsName);
        Assert.Equal(XamlNamespaces.Xaml, name.NamespaceUri);
    }

    [Fact]
    public void SetAttribute_WithUnknownPrefix_LeavesNamespaceNull()
    {
        XamlElement element = new("Label");
        element.SetAttribute("y:Thing", "Value");

        XamlAttribute attribute = Assert.Single(element.Attributes);
        Assert.Equal("y", attribute.Prefix);
        Assert.Null(attribute.NamespaceUri);
    }

    [Fact]
    public void AddChild_Throws_WhenNull()
    {
        XamlElement parent = new("Grid");
        Assert.Throws<ArgumentNullException>(() => parent.AddChild(null!));
    }

    [Fact]
    public void AddChild_Throws_WhenChildAlreadyHasParent()
    {
        XamlElement parent = new("Grid");
        XamlElement child = new("Label");
        parent.AddChild(child);

        Assert.Throws<InvalidOperationException>(() => parent.AddChild(child));
    }

    [Fact]
    public void AddChild_AppendsAndInsertsAtIndex()
    {
        XamlElement parent = new("Grid");
        XamlElement a = new("Label") { Text = "A" };
        XamlElement b = new("Label") { Text = "B" };
        XamlElement c = new("Label") { Text = "C" };
        XamlElement d = new("Label") { Text = "D" };

        parent.AddNode(new XamlText("text"));
        parent.AddChild(a);
        parent.AddNode(new XamlText("more"));
        parent.AddChild(b);
        parent.AddChild(c, 0);
        parent.AddChild(d, 99);

        Assert.Equal(["C", "A", "B", "D"], parent.Children.Select(e => e.Text!).ToArray());
        Assert.Same(parent, a.Parent);
        Assert.Same(parent, c.Parent);
        Assert.Equal(2, parent.Nodes.OfType<XamlText>().Count());
    }

    [Fact]
    public void AddChild_WithIndex_InsertsBetweenExistingElements()
    {
        XamlElement parent = new("Grid");
        XamlElement a = new("Label") { Text = "A" };
        XamlElement b = new("Label") { Text = "B" };
        XamlElement middle = new("Label") { Text = "M" };
        parent.AddChild(a);
        parent.AddChild(b);

        parent.AddChild(middle, 1);

        Assert.Equal(["A", "M", "B"], parent.Children.Select(e => e.Text!).ToArray());
    }

    [Fact]
    public void RemoveChild_HandlesNullMissingAndPresent()
    {
        XamlElement parent = new("Grid");
        XamlElement child = new("Label");
        XamlElement other = new("Label");
        parent.AddChild(child);

        Assert.Throws<ArgumentNullException>(() => parent.RemoveChild(null!));
        Assert.False(parent.RemoveChild(other));
        Assert.True(parent.RemoveChild(child));
        Assert.Null(child.Parent);
        Assert.Empty(parent.Children);
    }

    [Fact]
    public void IndexOfChild_HandlesNullFoundAndMissing()
    {
        XamlElement parent = new("Grid");
        XamlElement a = new("Label");
        XamlElement b = new("Label");
        XamlElement other = new("Label");
        parent.AddChild(a);
        parent.AddChild(b);

        Assert.Throws<ArgumentNullException>(() => parent.IndexOfChild(null!));
        Assert.Equal(0, parent.IndexOfChild(a));
        Assert.Equal(1, parent.IndexOfChild(b));
        Assert.Equal(-1, parent.IndexOfChild(other));
    }

    [Fact]
    public void AddNodeAndInsertNode_ValidateArgumentsAndClampIndex()
    {
        XamlElement element = new("Label");
        Assert.Throws<ArgumentNullException>(() => element.AddNode(null!));
        Assert.Throws<ArgumentNullException>(() => element.InsertNode(null!, 0));

        element.AddNode(new XamlText("a"));
        element.InsertNode(new XamlText("b"), -5);
        element.InsertNode(new XamlText("c"), 99);

        Assert.Equal("b", ((XamlText)element.Nodes[0]).Value);
        Assert.Equal("c", ((XamlText)element.Nodes[^1]).Value);
        Assert.All(element.Nodes, n => Assert.Same(element, n.Parent));
    }

    [Fact]
    public void Traversal_ReturnsDescendantsAndAncestors()
    {
        XamlElement root = new("ContentPage");
        XamlElement layout = new("VerticalStackLayout");
        XamlElement label = new("Label");
        XamlElement button = new("Button");
        root.AddChild(layout);
        layout.AddChild(label);
        layout.AddChild(button);

        Assert.Equal(["VerticalStackLayout", "Label", "Button"], root.Descendants().Select(e => e.LocalName).ToArray());
        Assert.Equal(["Label"], label.DescendantsAndSelf().Select(e => e.LocalName).ToArray());
        Assert.Equal(["VerticalStackLayout", "Label", "Button"], layout.DescendantsAndSelf().Select(e => e.LocalName).ToArray());
        Assert.Equal(["VerticalStackLayout", "ContentPage"], label.Ancestors().Select(e => e.LocalName).ToArray());
        Assert.Empty(root.Ancestors());
    }

    [Fact]
    public void FindByName_HandlesEmptyMissingAndFound()
    {
        XamlElement root = new("ContentPage");
        XamlElement label = new("Label");
        label.SetAttribute("x:Name", "Title");
        root.AddChild(label);

        Assert.Null(root.FindByName(null!));
        Assert.Null(root.FindByName(string.Empty));
        Assert.Null(root.FindByName("Missing"));
        Assert.Same(label, root.FindByName("Title"));
    }

    [Fact]
    public void Clone_DeepCopiesNamespacesAttributesAndNodes()
    {
        XamlElement root = new("ContentPage");
        root.AddNamespaceDeclaration(string.Empty, XamlNamespaces.Maui);
        root.AddNamespaceDeclaration("x", XamlNamespaces.Xaml);
        root.SetAttribute("x:Class", "Sample.MainPage");
        XamlElement layout = new("VerticalStackLayout");
        layout.SetAttribute("Spacing", "10");
        XamlElement label = new("Label");
        label.SetAttribute("Text", "Hello");
        layout.AddChild(label);
        layout.AddNode(new XamlText("tail"));
        layout.AddNode(new XamlComment("note"));
        root.AddChild(layout);

        XamlElement clone = root.Clone();

        Assert.NotSame(root, clone);
        Assert.Equal(2, clone.NamespaceDeclarations.Count);
        Assert.Equal("Sample.MainPage", clone.GetAttribute("x:Class"));
        Assert.Equal("10", clone.Children[0].GetAttribute("Spacing"));
        Assert.Equal("Hello", clone.Children[0].Children[0].GetAttribute("Text"));
        Assert.Equal("tail", clone.Children[0].Text);
        Assert.IsType<XamlComment>(clone.Children[0].Nodes[^1]);
        Assert.NotSame(root.Children[0], clone.Children[0]);
        Assert.NotSame(label, clone.Children[0].Children[0]);
        Assert.Same(clone, clone.Children[0].Parent);
        Assert.Same(clone.Children[0], clone.Children[0].Children[0].Parent);
    }

    [Fact]
    public void SplitName_SplitsPrefixAndLocalName()
    {
        Assert.Equal((string.Empty, "Text"), XamlElement.SplitName("Text"));
        Assert.Equal(("x", "Name"), XamlElement.SplitName("x:Name"));
        Assert.Equal(("Grid", "Row"), XamlElement.SplitName("Grid:Row"));
    }

    [Fact]
    public void GetDouble_ParsesValidValueAndReturnsNullForInvalid()
    {
        XamlElement element = new("Label");
        element.SetAttribute("WidthRequest", "120.5");
        element.SetAttribute("HeightRequest", "nope");

        Assert.Equal(120.5, element.GetDouble("WidthRequest"));
        Assert.Null(element.GetDouble("HeightRequest"));
        Assert.Null(element.GetDouble("Missing"));
    }

    [Fact]
    public void GetInt_ParsesValidValueAndReturnsDefaultForInvalid()
    {
        XamlElement element = new("Label");
        element.SetAttribute("Grid.Row", "2");
        element.SetAttribute("Grid.Column", "x");

        Assert.Equal(2, element.GetInt("Grid.Row", 0));
        Assert.Equal(7, element.GetInt("Grid.Column", 7));
        Assert.Equal(9, element.GetInt("Missing", 9));
    }
}

public class XamlDocumentTests
{
    [Fact]
    public void Constructor_Throws_WhenRootIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new XamlDocument(null!));
    }

    [Fact]
    public void Document_ExposesRootNamespacesAndDefaults()
    {
        XamlElement root = new("ContentPage");
        XamlDocument document = new(root);

        Assert.Same(root, document.Root);
        Assert.True(document.HasXmlDeclaration);
        Assert.Same(root.NamespaceDeclarations, document.Namespaces);
    }

    [Fact]
    public void ParseAndToXaml_RoundTrips()
    {
        XamlDocument document = XamlDocument.Parse(TestFiles.SimplePage);

        Assert.True(document.HasXmlDeclaration);
        Assert.Equal("ContentPage", document.Root.LocalName);
        Assert.Equal("MauiDesignerApp.MainPage", document.Root.GetAttribute("x:Class"));
        Assert.NotNull(document.FindByName("TitleLabel"));

        string text = document.ToXaml();
        XamlDocument reparsed = XamlDocument.Parse(text);
        Assert.Equal(text, reparsed.ToXaml());
    }

    [Fact]
    public void GetPrefix_ReturnsPrefixOrNull()
    {
        XamlDocument document = XamlDocument.Parse(TestFiles.SimplePage);

        Assert.Equal("x", document.GetPrefix(XamlNamespaces.Xaml));
        Assert.Null(document.GetPrefix("http://missing"));
    }

    [Fact]
    public void EnsureNamespace_AddsOnce()
    {
        XamlDocument document = new(new XamlElement("ContentPage"));
        document.EnsureNamespace("x", XamlNamespaces.Xaml);
        document.EnsureNamespace("x", XamlNamespaces.Xaml);

        Assert.Single(document.Namespaces);
        Assert.Equal("x", document.GetPrefix(XamlNamespaces.Xaml));
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        XamlDocument document = XamlDocument.Parse(TestFiles.SimplePage);
        XamlDocument clone = document.Clone();

        clone.Root.SetAttribute("Title", "Other");
        Assert.Null(document.Root.GetAttribute("Title"));
        Assert.Equal("Other", clone.Root.GetAttribute("Title"));
    }
}

public class XamlParserTests
{
    [Fact]
    public void Parse_Throws_WhenInputIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => XamlParser.Parse(null!));
    }

    [Fact]
    public void XamlParseException_StoresMessage()
    {
        XamlParseException exception = new("bad xaml");
        Assert.Equal("bad xaml", exception.Message);
    }

    [Fact]
    public void Parse_ThrowsXamlParseException_ForMalformedXml()
    {
        XamlParseException exception = Assert.Throws<XamlParseException>(() => XamlParser.Parse("<ContentPage><Label></ContentPage>"));
        Assert.Contains("Invalid XAML at line", exception.Message);
        Assert.IsType<System.Xml.XmlException>(exception.InnerException);
    }

    [Fact]
    public void Parse_ThrowsXamlParseException_ForEmptyInput()
    {
        Assert.Throws<XamlParseException>(() => XamlParser.Parse(string.Empty));
    }

    [Fact]
    public void Parse_WithoutXmlDeclaration_SetsFlagFalse()
    {
        XamlDocument document = XamlParser.Parse("<ContentPage xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\" />");

        Assert.False(document.HasXmlDeclaration);
        Assert.Equal(XamlNamespaces.Maui, document.Root.NamespaceUri);
    }

    [Fact]
    public void Parse_HandlesCommentsCDataTextWhitespaceAndPrefixes()
    {
        const string xaml = """
            <?xml version="1.0" encoding="utf-8" ?>
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
                         xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
                         xmlns:controls="http://example.com/controls"
                         x:Class="Sample.MainPage">
                <!-- a comment -->
                <controls:Card Title="Hi &amp; bye">
                    <Label>Some text</Label>
                    <Label><![CDATA[<b>raw</b>]]></Label>
                    <Label><![CDATA[   ]]></Label>
                    <Label>   </Label>
                </controls:Card>
                <!-- trailing -->
            </ContentPage>
            """;

        XamlDocument document = XamlParser.Parse(xaml);

        XamlElement root = document.Root;
        Assert.Equal("ContentPage", root.LocalName);
        Assert.Equal(string.Empty, root.Prefix);
        Assert.Equal("x", root.NamespaceDeclarations.Single(n => n.Prefix == "x").Prefix);
        Assert.Equal(3, root.NamespaceDeclarations.Count);
        Assert.Equal("Sample.MainPage", root.GetAttribute("x:Class"));
        Assert.IsType<XamlComment>(root.Nodes[0]);
        Assert.IsType<XamlComment>(root.Nodes[^1]);

        XamlElement card = root.Children[0];
        Assert.Equal("controls", card.Prefix);
        Assert.Equal("http://example.com/controls", card.NamespaceUri);
        Assert.Equal("Hi & bye", card.GetAttribute("Title"));
        Assert.Equal("Some text", card.Children[0].Text);
        Assert.Equal("<b>raw</b>", card.Children[1].Text);
        Assert.Null(card.Children[2].Text);
        Assert.Null(card.Children[3].Text);
    }

    [Fact]
    public void Parse_CommentOnlyDocument_ThrowsXamlParseException()
    {
        Assert.Throws<XamlParseException>(() => XamlParser.Parse("<!-- only a comment -->"));
    }

    [Fact]
    public void Parse_ImplicitMauiNamespaces_AreInjectedForTemplateXaml()
    {
        const string xaml = "<ContentPage x:Class=\"Sample.MainPage\"><Label Text=\"Hi\" /></ContentPage>";

        XamlDocument document = XamlParser.Parse(xaml);

        Assert.Equal(XamlNamespaces.Maui, document.Root.NamespaceUri);
        Assert.Equal("Sample.MainPage", document.Root.GetAttribute("x:Class"));
        Assert.False(document.HasXmlDeclaration);
        string written = document.ToXaml();
        Assert.Contains("xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\"", written);
        Assert.Contains("xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\"", written);
        Assert.Equal(XamlNamespaces.Maui, document.Root.Children[0].NamespaceUri);
    }

    [Fact]
    public void Parse_ImplicitNamespaces_InjectsOnlyMissingDeclarations()
    {
        XamlDocument defaultOnly = XamlParser.Parse(
            "<ContentPage xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\" x:Class=\"A\" />");
        Assert.Equal(XamlNamespaces.Xaml, defaultOnly.Root.Attributes.Single(a => a.LocalName == "Class").NamespaceUri);
        Assert.Single(defaultOnly.Root.NamespaceDeclarations, n => n.Prefix == "x");

        XamlDocument xOnly = XamlParser.Parse(
            "<ContentPage xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\" x:Class=\"A\"><Label Text=\"Hi\" /></ContentPage>");
        Assert.Equal(string.Empty, xOnly.Root.NamespaceUri);
        Assert.Equal("A", xOnly.Root.GetAttribute("x:Class"));

        string injectedDefault = XamlParser.InjectImplicitNamespaces(
            "<ContentPage xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\" x:Class=\"A\">");
        Assert.Contains("xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\"", injectedDefault);
    }

    [Fact]
    public void Parse_ImplicitNamespaces_ThrowsWhenCustomPrefixIsStillUndeclared()
    {
        XamlParseException exception = Assert.Throws<XamlParseException>(() => XamlParser.Parse(
            "<ContentPage xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\" x:Class=\"A\"><Label controls:Thing=\"1\" /></ContentPage>"));
        Assert.Contains("undeclared prefix", exception.Message);
    }

    [Fact]
    public void InjectImplicitNamespaces_SkipsDeclarationsCommentsAndClosingTags()
    {
        string withPrologAndComments = "<?xml version=\"1.0\" ?>\n<!-- note -->\n</ignored><ContentPage x:Class=\"A\">";
        string injected = XamlParser.InjectImplicitNamespaces(withPrologAndComments);
        Assert.Contains("<ContentPage xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\" x:Class=\"A\">", injected);

        Assert.Equal("plain text", XamlParser.InjectImplicitNamespaces("plain text"));
        Assert.Equal("<", XamlParser.InjectImplicitNamespaces("<"));
        Assert.Equal("<?xml", XamlParser.InjectImplicitNamespaces("<?xml"));
        Assert.Equal("<ContentPage x", XamlParser.InjectImplicitNamespaces("<ContentPage x"));
        Assert.Equal("</closing>", XamlParser.InjectImplicitNamespaces("</closing>"));

        string both = "<ContentPage xmlns=\"http://schemas.microsoft.com/dotnet/2021/maui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2009/xaml\">";
        Assert.Equal(both, XamlParser.InjectImplicitNamespaces(both));

        string quoted = "<ContentPage x:Class=\"A>B\">";
        Assert.Contains("x:Class=\"A>B\"", XamlParser.InjectImplicitNamespaces(quoted));

        string singleQuoted = "<ContentPage x:Class='A>B'>";
        Assert.Contains("x:Class='A>B'", XamlParser.InjectImplicitNamespaces(singleQuoted));

        Assert.Equal("<ContentPage x:Class=\"unterminated", XamlParser.InjectImplicitNamespaces("<ContentPage x:Class=\"unterminated"));
    }

    [Fact]
    public void InjectImplicitNamespaces_ThrowsWhenInputIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => XamlParser.InjectImplicitNamespaces(null!));
    }
}

public class XamlWriterTests
{
    [Fact]
    public void Write_Throws_WhenDocumentIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => XamlWriter.Write(null!));
    }

    [Fact]
    public void Write_FormatsAttributesAndChildren()
    {
        const string xaml = """
            <?xml version="1.0" encoding="utf-8" ?>
            <ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
                         xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
                         x:Class="Sample.MainPage">
                <VerticalStackLayout Spacing="10">
                    <Label Text="Hello" />
                </VerticalStackLayout>
            </ContentPage>
            """;

        XamlDocument document = XamlDocument.Parse(xaml);
        string written = XamlWriter.Write(document);

        Assert.Equal(xaml.Replace("\r\n", "\n") + "\n", written.Replace("\r\n", "\n"));
    }

    [Fact]
    public void Write_WithoutDeclaration_OmitsXmlLine()
    {
        XamlDocument document = new(new XamlElement("ContentPage")) { HasXmlDeclaration = false };
        Assert.Equal("<ContentPage />\n", XamlWriter.Write(document));
    }

    [Fact]
    public void Write_EscapesAttributesAndText()
    {
        XamlElement root = new("Label");
        root.SetAttribute("Text", "a & b < c > d \"e\"");
        XamlElement label = new("Label");
        label.AddNode(new XamlText("x & y < z > w"));
        root.AddChild(label);

        string written = XamlWriter.Write(new XamlDocument(root));

        Assert.Contains("Text=\"a &amp; b &lt; c &gt; d &quot;e&quot;\"", written);
        Assert.Contains("<Label>x &amp; y &lt; z &gt; w</Label>", written);
    }

    [Fact]
    public void Write_TextAndCommentOnlyElements()
    {
        XamlElement root = new("VerticalStackLayout");
        XamlElement textOnly = new("Label");
        textOnly.AddNode(new XamlText("Hello"));
        XamlElement commentOnly = new("Label");
        commentOnly.AddNode(new XamlComment(" note "));
        XamlElement mixed = new("Label");
        mixed.AddNode(new XamlText("Hi"));
        mixed.AddNode(new XamlComment(" c "));
        root.AddChild(textOnly);
        root.AddChild(commentOnly);
        root.AddChild(mixed);

        string written = XamlWriter.Write(new XamlDocument(root) { HasXmlDeclaration = false });

        Assert.Contains("<Label>Hello</Label>", written);
        Assert.Contains("<Label><!-- note --></Label>", written);
        Assert.Contains("<Label>Hi<!-- c --></Label>", written);
    }

    [Fact]
    public void Write_ElementWithTextAndCommentChildren_SkipsWhitespaceText()
    {
        XamlElement root = new("VerticalStackLayout");
        root.AddNode(new XamlText("   "));
        root.AddNode(new XamlText("loose text"));
        root.AddNode(new XamlComment(" comment "));
        root.AddChild(new XamlElement("Label"));

        string written = XamlWriter.Write(new XamlDocument(root) { HasXmlDeclaration = false });

        Assert.Contains("    <!-- comment -->\n", written);
        Assert.Contains("    loose text\n", written);
        Assert.DoesNotContain("   \n", written);
        Assert.Contains("    <Label />\n", written);
    }
}
