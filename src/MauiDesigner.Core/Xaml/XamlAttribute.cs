namespace MauiDesigner.Core.Xaml;

/// <summary>A single XML attribute on a XAML element.</summary>
public sealed class XamlAttribute
{
    public XamlAttribute(string prefix, string localName, string? namespaceUri, string value)
    {
        Prefix = prefix ?? string.Empty;
        LocalName = localName ?? throw new ArgumentNullException(nameof(localName));
        NamespaceUri = namespaceUri;
        Value = value ?? string.Empty;
    }

    public string Prefix { get; }

    public string LocalName { get; }

    public string? NamespaceUri { get; }

    public string Value { get; set; }

    public string QualifiedName => Prefix.Length == 0 ? LocalName : $"{Prefix}:{LocalName}";

    public bool IsName => LocalName == "Name";

    public XamlAttribute Clone() => new(Prefix, LocalName, NamespaceUri, Value);
}
