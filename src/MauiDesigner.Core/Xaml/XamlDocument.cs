namespace MauiDesigner.Core.Xaml;

/// <summary>A parsed MAUI XAML document.</summary>
public sealed class XamlDocument
{
    public XamlDocument(XamlElement root)
    {
        Root = root ?? throw new ArgumentNullException(nameof(root));
        Root.Parent = null;
    }

    public XamlElement Root { get; }

    public bool HasXmlDeclaration { get; set; } = true;

    public IReadOnlyList<XamlNamespace> Namespaces => Root.NamespaceDeclarations;

    public static XamlDocument Parse(string xaml) => XamlParser.Parse(xaml);

    public string ToXaml() => XamlWriter.Write(this);

    public XamlElement? FindByName(string name) => Root.FindByName(name);

    public string? GetPrefix(string namespaceUri)
    {
        return Root.NamespaceDeclarations.FirstOrDefault(n => n.Uri == namespaceUri)?.Prefix;
    }

    public void EnsureNamespace(string prefix, string uri)
    {
        Root.AddNamespaceDeclaration(prefix, uri);
    }

    public XamlDocument Clone() => Parse(ToXaml());
}
