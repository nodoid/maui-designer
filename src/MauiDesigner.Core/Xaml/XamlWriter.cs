using System.Text;

namespace MauiDesigner.Core.Xaml;

/// <summary>Writes a <see cref="XamlDocument"/> back to formatted XAML text.</summary>
public static class XamlWriter
{
    private const int IndentSize = 4;

    public static string Write(XamlDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        StringBuilder builder = new();
        if (document.HasXmlDeclaration)
        {
            builder.Append("<?xml version=\"1.0\" encoding=\"utf-8\" ?>\n");
        }

        WriteElement(builder, document.Root, 0);
        builder.Append('\n');
        return builder.ToString();
    }

    private static void WriteElement(StringBuilder builder, XamlElement element, int depth)
    {
        string indent = new(' ', depth * IndentSize);
        builder.Append(indent).Append('<').Append(element.QualifiedName);

        List<(string Name, string Value)> attributes = [];
        foreach (XamlNamespace ns in element.NamespaceDeclarations)
        {
            attributes.Add((ns.Prefix.Length == 0 ? "xmlns" : $"xmlns:{ns.Prefix}", ns.Uri));
        }

        foreach (XamlAttribute attribute in element.Attributes)
        {
            attributes.Add((attribute.QualifiedName, attribute.Value));
        }

        int attributeIndent = indent.Length + 1 + element.QualifiedName.Length + 1;
        for (int i = 0; i < attributes.Count; i++)
        {
            if (i == 0)
            {
                builder.Append(' ');
            }
            else
            {
                builder.Append('\n').Append(' ', attributeIndent);
            }

            builder.Append(attributes[i].Name).Append("=\"").Append(EscapeAttribute(attributes[i].Value)).Append('"');
        }

        if (element.Nodes.Count == 0)
        {
            builder.Append(" />");
            return;
        }

        builder.Append('>');
        bool hasElementChildren = element.Nodes.Any(n => n is XamlElement);
        if (!hasElementChildren)
        {
            foreach (XamlNode node in element.Nodes)
            {
                switch (node)
                {
                    case XamlText text:
                        builder.Append(EscapeText(text.Value));
                        break;
                    case XamlComment comment:
                        builder.Append("<!--").Append(comment.Value).Append("-->");
                        break;
                }
            }

            builder.Append("</").Append(element.QualifiedName).Append('>');
            return;
        }

        builder.Append('\n');
        foreach (XamlNode node in element.Nodes)
        {
            switch (node)
            {
                case XamlElement child:
                    WriteElement(builder, child, depth + 1);
                    builder.Append('\n');
                    break;
                case XamlText text when !string.IsNullOrWhiteSpace(text.Value):
                    builder.Append(' ', (depth + 1) * IndentSize).Append(EscapeText(text.Value)).Append('\n');
                    break;
                case XamlComment comment:
                    builder.Append(' ', (depth + 1) * IndentSize).Append("<!--").Append(comment.Value).Append("-->\n");
                    break;
            }
        }

        builder.Append(indent).Append("</").Append(element.QualifiedName).Append('>');
    }

    private static string EscapeAttribute(string value)
    {
        return value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);
    }

    private static string EscapeText(string value)
    {
        return value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);
    }
}
