using System.Globalization;

namespace MauiDesigner.Core.Xaml;

/// <summary>An element in a MAUI XAML document.</summary>
public sealed class XamlElement : XamlNode
{
    private readonly List<XamlAttribute> _attributes = [];
    private readonly List<XamlNode> _nodes = [];
    private readonly List<XamlNamespace> _namespaceDeclarations = [];

    public XamlElement(string localName, string namespaceUri = XamlNamespaces.Maui, string prefix = "")
    {
        if (string.IsNullOrWhiteSpace(localName))
        {
            throw new ArgumentException("An element name is required.", nameof(localName));
        }

        LocalName = localName;
        NamespaceUri = namespaceUri ?? string.Empty;
        Prefix = prefix ?? string.Empty;
    }

    public string LocalName { get; }

    public string NamespaceUri { get; }

    public string Prefix { get; }

    public string QualifiedName => Prefix.Length == 0 ? LocalName : $"{Prefix}:{LocalName}";

    public IReadOnlyList<XamlAttribute> Attributes => _attributes;

    public IReadOnlyList<XamlNode> Nodes => _nodes;

    public IReadOnlyList<XamlElement> Children => _nodes.OfType<XamlElement>().ToList();

    public IReadOnlyList<XamlNamespace> NamespaceDeclarations => _namespaceDeclarations;

    public bool IsPropertyElement => LocalName.Contains('.', StringComparison.Ordinal);

    public string? Name
    {
        get
        {
            XamlAttribute? named = _attributes.FirstOrDefault(a => a.IsName && a.Prefix == "x")
                ?? _attributes.FirstOrDefault(a => a.IsName);
            return named?.Value;
        }
        set
        {
            if (value is null)
            {
                _attributes.RemoveAll(a => a.IsName);
                return;
            }

            SetAttribute("x:Name", value);
        }
    }

    public string? Text
    {
        get
        {
            List<XamlText> texts = _nodes.OfType<XamlText>().ToList();
            return texts.Count == 0 ? null : string.Concat(texts.Select(t => t.Value));
        }
        set
        {
            _nodes.RemoveAll(n => n is XamlText);
            if (!string.IsNullOrEmpty(value))
            {
                InsertNode(new XamlText(value), 0);
            }
        }
    }

    public void AddNamespaceDeclaration(string prefix, string uri)
    {
        if (_namespaceDeclarations.Any(n => n.Prefix == prefix && n.Uri == uri))
        {
            return;
        }

        _namespaceDeclarations.Add(new XamlNamespace(prefix, uri));
    }

    public void AddAttribute(XamlAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        _attributes.Add(attribute);
    }

    public string? GetAttribute(string qualifiedName)
    {
        if (string.IsNullOrEmpty(qualifiedName))
        {
            return null;
        }

        (string prefix, string local) = SplitName(qualifiedName);
        XamlAttribute? attribute = prefix.Length > 0
            ? _attributes.FirstOrDefault(a => a.Prefix == prefix && a.LocalName == local)
            : _attributes.FirstOrDefault(a => a.LocalName == local);
        return attribute?.Value;
    }

    public void SetAttribute(string qualifiedName, string? value)
    {
        if (string.IsNullOrWhiteSpace(qualifiedName))
        {
            throw new ArgumentException("An attribute name is required.", nameof(qualifiedName));
        }

        (string prefix, string local) = SplitName(qualifiedName);
        XamlAttribute? existing = _attributes.FirstOrDefault(a => a.Prefix == prefix && a.LocalName == local);
        if (value is null)
        {
            if (existing is not null)
            {
                _attributes.Remove(existing);
            }

            return;
        }

        if (existing is not null)
        {
            existing.Value = value;
            return;
        }

        if (prefix.Length > 0)
        {
            EnsurePrefix(prefix);
        }

        _attributes.Add(new XamlAttribute(prefix, local, ResolveNamespace(prefix), value));
    }

    public void AddChild(XamlElement child, int? index = null)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (child.Parent is not null)
        {
            throw new InvalidOperationException("The element already has a parent.");
        }

        int elementCount = _nodes.Count(n => n is XamlElement);
        int target = index is null ? elementCount : Math.Clamp(index.Value, 0, elementCount);
        if (target >= elementCount)
        {
            _nodes.Add(child);
        }
        else
        {
            int seen = 0;
            int nodeIndex = _nodes.Count;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i] is XamlElement)
                {
                    if (seen == target)
                    {
                        nodeIndex = i;
                        break;
                    }

                    seen++;
                }
            }

            _nodes.Insert(nodeIndex, child);
        }

        child.Parent = this;
    }

    public bool RemoveChild(XamlElement child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (!_nodes.Remove(child))
        {
            return false;
        }

        child.Parent = null;
        return true;
    }

    public int IndexOfChild(XamlElement child)
    {
        ArgumentNullException.ThrowIfNull(child);
        int index = 0;
        foreach (XamlNode node in _nodes)
        {
            if (node is XamlElement element)
            {
                if (ReferenceEquals(element, child))
                {
                    return index;
                }

                index++;
            }
        }

        return -1;
    }

    public void AddNode(XamlNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Parent = this;
        _nodes.Add(node);
    }

    public void InsertNode(XamlNode node, int index)
    {
        ArgumentNullException.ThrowIfNull(node);
        node.Parent = this;
        _nodes.Insert(Math.Clamp(index, 0, _nodes.Count), node);
    }

    public IEnumerable<XamlElement> Descendants()
    {
        foreach (XamlElement child in Children)
        {
            yield return child;
            foreach (XamlElement descendant in child.Descendants())
            {
                yield return descendant;
            }
        }
    }

    public IEnumerable<XamlElement> DescendantsAndSelf()
    {
        yield return this;
        foreach (XamlElement descendant in Descendants())
        {
            yield return descendant;
        }
    }

    public IEnumerable<XamlElement> Ancestors()
    {
        XamlElement? current = Parent;
        while (current is not null)
        {
            yield return current;
            current = current.Parent;
        }
    }

    public XamlElement? FindByName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return DescendantsAndSelf().FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.Ordinal));
    }

    public XamlElement Clone()
    {
        XamlElement clone = new(LocalName, NamespaceUri, Prefix);
        foreach (XamlNamespace ns in _namespaceDeclarations)
        {
            clone.AddNamespaceDeclaration(ns.Prefix, ns.Uri);
        }

        foreach (XamlAttribute attribute in _attributes)
        {
            clone.AddAttribute(attribute.Clone());
        }

        foreach (XamlNode node in _nodes)
        {
            switch (node)
            {
                case XamlElement child:
                    clone.AddChild(child.Clone());
                    break;
                case XamlText text:
                    clone.AddNode(new XamlText(text.Value));
                    break;
                case XamlComment comment:
                    clone.AddNode(new XamlComment(comment.Value));
                    break;
            }
        }

        return clone;
    }

    public static (string Prefix, string LocalName) SplitName(string qualifiedName)
    {
        int colon = qualifiedName.IndexOf(':', StringComparison.Ordinal);
        return colon < 0
            ? (string.Empty, qualifiedName)
            : (qualifiedName[..colon], qualifiedName[(colon + 1)..]);
    }

    private string? ResolveNamespace(string prefix)
    {
        if (prefix.Length == 0)
        {
            return NamespaceUri;
        }

        if (prefix == "x")
        {
            return XamlNamespaces.Xaml;
        }

        for (XamlElement? current = this; current is not null; current = current.Parent)
        {
            XamlNamespace? declaration = current._namespaceDeclarations.FirstOrDefault(n => n.Prefix == prefix);
            if (declaration is not null)
            {
                return declaration.Uri;
            }
        }

        return null;
    }

    private void EnsurePrefix(string prefix)
    {
        XamlElement root = this;
        while (root.Parent is not null)
        {
            root = root.Parent;
        }

        if (root._namespaceDeclarations.Any(n => n.Prefix == prefix))
        {
            return;
        }

        if (prefix == "x")
        {
            root.AddNamespaceDeclaration("x", XamlNamespaces.Xaml);
        }
    }

    public double? GetDouble(string attributeName)
    {
        string? raw = GetAttribute(attributeName);
        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : null;
    }

    public int GetInt(string attributeName, int defaultValue)
    {
        string? raw = GetAttribute(attributeName);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : defaultValue;
    }
}
