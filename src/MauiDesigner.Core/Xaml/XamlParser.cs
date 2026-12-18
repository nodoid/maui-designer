using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace MauiDesigner.Core.Xaml;

/// <summary>Parses MAUI XAML text into a <see cref="XamlDocument"/>.</summary>
public static class XamlParser
{
    public static XamlDocument Parse(string xaml)
    {
        ArgumentNullException.ThrowIfNull(xaml);

        XDocument document;
        try
        {
            document = Load(xaml);
        }
        catch (XmlException first)
        {
            if (!first.Message.Contains("undeclared prefix", StringComparison.OrdinalIgnoreCase))
            {
                throw Wrap(first);
            }

            string patched = InjectImplicitNamespaces(xaml);
            try
            {
                document = Load(patched);
            }
            catch (XmlException second)
            {
                throw Wrap(second);
            }
        }

        bool hasDeclaration = xaml.TrimStart().StartsWith("<?xml", StringComparison.Ordinal);
        XamlElement root = ConvertElement(document.Root!);
        return new XamlDocument(root) { HasXmlDeclaration = hasDeclaration };
    }

    /// <summary>
    /// Adds the standard MAUI default namespace and the x: prefix to the root
    /// start tag when they are missing. .NET MAUI templates use implicit
    /// namespaces, which strict XML readers reject.
    /// </summary>
    public static string InjectImplicitNamespaces(string xaml)
    {
        ArgumentNullException.ThrowIfNull(xaml);

        int index = 0;
        while (index < xaml.Length)
        {
            int open = xaml.IndexOf('<', index);
            if (open < 0 || open + 1 >= xaml.Length)
            {
                break;
            }

            char next = xaml[open + 1];
            if (next == '?' || next == '!')
            {
                int close = xaml.IndexOf('>', open);
                if (close < 0)
                {
                    break;
                }

                index = close + 1;
                continue;
            }

            if (next == '/')
            {
                index = open + 1;
                continue;
            }

            int end = FindTagEnd(xaml, open);
            if (end < 0)
            {
                break;
            }

            string tag = xaml[open..(end + 1)];
            StringBuilder additions = new();
            if (!Regex.IsMatch(tag, @"\sxmlns\s*="))
            {
                additions.Append(" xmlns=\"").Append(XamlNamespaces.Maui).Append('"');
            }

            if (!Regex.IsMatch(tag, @"\sxmlns:x\s*="))
            {
                additions.Append(" xmlns:x=\"").Append(XamlNamespaces.Xaml).Append('"');
            }

            int nameEnd = open + 1;
            while (nameEnd < xaml.Length && !char.IsWhiteSpace(xaml[nameEnd]) && xaml[nameEnd] != '>' && xaml[nameEnd] != '/')
            {
                nameEnd++;
            }

            return string.Concat(xaml.AsSpan(0, nameEnd), additions.ToString(), xaml.AsSpan(nameEnd));
        }

        return xaml;
    }

    private static XDocument Load(string xaml)
    {
        return XDocument.Parse(xaml, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
    }

    private static XamlParseException Wrap(XmlException exception)
    {
        return new XamlParseException(
            $"Invalid XAML at line {exception.LineNumber}, position {exception.LinePosition}: {exception.Message}",
            exception);
    }

    private static int FindTagEnd(string text, int open)
    {
        char quote = '\0';
        for (int i = open + 1; i < text.Length; i++)
        {
            char current = text[i];
            if (quote != '\0')
            {
                if (current == quote)
                {
                    quote = '\0';
                }
            }
            else if (current is '"' or '\'')
            {
                quote = current;
            }
            else if (current == '>')
            {
                return i;
            }
        }

        return -1;
    }

    private static XamlElement ConvertElement(XElement source)
    {
        string prefix = source.GetPrefixOfNamespace(source.Name.Namespace) ?? string.Empty;
        XamlElement element = new(source.Name.LocalName, source.Name.NamespaceName, prefix);

        foreach (XAttribute declaration in source.Attributes().Where(a => a.IsNamespaceDeclaration))
        {
            string nsPrefix = declaration.Name.LocalName == "xmlns" ? string.Empty : declaration.Name.LocalName;
            element.AddNamespaceDeclaration(nsPrefix, declaration.Value);
        }

        foreach (XAttribute attribute in source.Attributes().Where(a => !a.IsNamespaceDeclaration))
        {
            string attrPrefix = attribute.Parent?.GetPrefixOfNamespace(attribute.Name.Namespace) ?? string.Empty;
            element.AddAttribute(new XamlAttribute(attrPrefix, attribute.Name.LocalName, attribute.Name.NamespaceName, attribute.Value));
        }

        foreach (XNode node in source.Nodes())
        {
            switch (node)
            {
                case XElement child:
                    element.AddChild(ConvertElement(child));
                    break;
                case XCData cdata when !string.IsNullOrWhiteSpace(cdata.Value):
                    element.AddNode(new XamlText(cdata.Value));
                    break;
                case XText text when !string.IsNullOrWhiteSpace(text.Value):
                    element.AddNode(new XamlText(text.Value));
                    break;
                case XComment comment:
                    element.AddNode(new XamlComment(comment.Value));
                    break;
            }
        }

        return element;
    }
}
