using System.Text;
using System.Text.RegularExpressions;
using MauiDesigner.Core.Document;
using MauiDesigner.Core.Properties;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.CodeGen;

/// <summary>Generates and removes code-behind boilerplate for designer events, commands, and bindings.</summary>
public static class CodeBehindGenerator
{
    public const string StartMarker = "// <MAUI Designer generated>";
    public const string EndMarker = "// </MAUI Designer generated>";

    private static readonly HashSet<string> _eventNames = new(StringComparer.Ordinal)
    {
        "Clicked", "Pressed", "Released", "Tapped", "DoubleTapped", "TextChanged", "Completed", "EntryCompleted",
        "SearchButtonPressed", "SelectionChanged", "SelectedIndexChanged", "CheckedChanged", "Toggled", "ValueChanged",
        "DragStarted", "DragCompleted", "DateSelected", "Appearing", "Disappearing", "Navigating", "Navigated",
        "Loaded", "Unloaded", "SizeChanged", "Focused", "Unfocused", "ItemTapped", "ItemSelected",
        "PositionChanged", "CurrentItemChanged", "Refreshing", "RemainingItemsThresholdReached",
        "DragStarting", "DropCompleted", "DragOver", "DragLeave", "PropertyChanged",
        "ChildAdded", "ChildRemoved", "Scrolled", "Zoomed", "PanUpdated",
        "PinchUpdated", "Swiped", "SwipeStarted", "SwipeChanging", "SwipeEnded",
    };

    private static readonly Regex _identifier = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public static bool IsEventName(string? name) => name is not null && _eventNames.Contains(name);

    public static string? ExtractCommandName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string candidate = value.Trim();
        if (candidate.StartsWith('{'))
        {
            if (!candidate.EndsWith('}'))
            {
                return null;
            }

            string inner = candidate[1..^1].Trim();
            if (!inner.StartsWith("Binding", StringComparison.Ordinal))
            {
                return null;
            }

            inner = inner["Binding".Length..].Trim();
            if (inner.StartsWith("Path=", StringComparison.Ordinal))
            {
                inner = inner["Path=".Length..].Trim();
            }

            int end = inner.IndexOfAny([',', ' ', '=']);
            if (end >= 0)
            {
                inner = inner[..end];
            }

            candidate = inner;
        }

        return _identifier.IsMatch(candidate) ? candidate : null;
    }

    public static string? ExtractBindingPath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string candidate = value.Trim();
        if (!candidate.StartsWith('{') || !candidate.EndsWith('}'))
        {
            return null;
        }

        string inner = candidate[1..^1].Trim();
        if (!inner.StartsWith("Binding", StringComparison.Ordinal))
        {
            return null;
        }

        inner = inner["Binding".Length..].Trim();
        if (inner.StartsWith("Path=", StringComparison.Ordinal))
        {
            inner = inner["Path=".Length..].Trim();
        }
        else if (inner.StartsWith("Source=", StringComparison.Ordinal)
            || inner.StartsWith("RelativeSource=", StringComparison.Ordinal))
        {
            return null;
        }

        int end = inner.IndexOfAny([',', ' ', '=']);
        if (end >= 0)
        {
            inner = inner[..end];
        }

        return _identifier.IsMatch(inner) ? inner : null;
    }

    public static string? ExtractEventHandlerName(string? eventName, string? value)
    {
        if (!IsEventName(eventName) || string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string candidate = value.Trim();
        return _identifier.IsMatch(candidate) ? candidate : null;
    }

    public static bool ContainsEvent(DesignerDocument document, string handlerName)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AnyAttribute(
            document.Document.Root,
            (name, value) => IsEventName(name) && string.Equals(value.Trim(), handlerName, StringComparison.Ordinal));
    }

    public static bool ContainsCommand(DesignerDocument document, string commandName)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AnyAttribute(
            document.Document.Root,
            (name, value) => name.EndsWith("Command", StringComparison.Ordinal)
                && string.Equals(ExtractCommandName(value), commandName, StringComparison.Ordinal));
    }

    public static bool Sync(DesignerDocument document, string attributeName, string? oldValue, string? newValue)
    {
        ArgumentNullException.ThrowIfNull(document);
        bool changed = false;
        if (IsEventName(attributeName))
        {
            string? oldHandler = ExtractEventHandlerName(attributeName, oldValue);
            string? newHandler = ExtractEventHandlerName(attributeName, newValue);
            if (oldHandler is not null
                && !string.Equals(oldHandler, newHandler, StringComparison.Ordinal)
                && !ContainsEvent(document, oldHandler))
            {
                changed |= RemoveEventHandler(document, oldHandler);
            }
        }
        else if (attributeName.EndsWith("Command", StringComparison.Ordinal))
        {
            string? oldCommand = ExtractCommandName(oldValue);
            string? newCommand = ExtractCommandName(newValue);
            if (oldCommand is not null
                && !string.Equals(oldCommand, newCommand, StringComparison.Ordinal)
                && !ContainsCommand(document, oldCommand))
            {
                changed |= RemoveCommandProperty(document, oldCommand);
            }
        }

        changed |= Generate(document);
        return changed;
    }

    public static bool Generate(DesignerDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        string? codeBehindPath = GetCodeBehindPath(document);
        if (codeBehindPath is null || !File.Exists(codeBehindPath))
        {
            return false;
        }

        string original = File.ReadAllText(codeBehindPath);
        string stripped = RemoveGeneratedBlock(original);
        List<string> members = CollectMembers(document, stripped);
        string block = BuildBlock(members, DetectMemberIndent(stripped));
        string updated;
        if (TryFindGeneratedRange(original, out int start, out int end))
        {
            updated = original[..start] + (block.Length == 0 ? string.Empty : block + "\n") + original[end..];
        }
        else if (block.Length > 0)
        {
            updated = InsertBlock(stripped, block);
        }
        else
        {
            return false;
        }

        return WriteIfChanged(codeBehindPath, original, updated);
    }

    public static bool RemoveEventHandler(DesignerDocument document, string handlerName)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(handlerName);
        return EditCodeBehind(document, text => RemoveMethod(text, handlerName));
    }

    public static bool RemoveCommandProperty(DesignerDocument document, string commandName)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(commandName);
        return EditCodeBehind(document, text => RemoveProperty(text, commandName));
    }

    private static bool EditCodeBehind(DesignerDocument document, Func<string, string> edit)
    {
        string? codeBehindPath = GetCodeBehindPath(document);
        if (codeBehindPath is null || !File.Exists(codeBehindPath))
        {
            return false;
        }

        string original = File.ReadAllText(codeBehindPath);
        return WriteIfChanged(codeBehindPath, original, edit(original));
    }

    private static bool WriteIfChanged(string path, string original, string updated)
    {
        if (string.Equals(original, updated, StringComparison.Ordinal))
        {
            return false;
        }

        File.WriteAllText(path, updated, new UTF8Encoding(false));
        return true;
    }

    private static string? GetCodeBehindPath(DesignerDocument document)
    {
        if (string.IsNullOrEmpty(document.FilePath))
        {
            return null;
        }

        return document.FilePath.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase)
            ? document.FilePath + ".cs"
            : Path.ChangeExtension(document.FilePath, ".cs");
    }

    private static bool AnyAttribute(XamlElement element, Func<string, string, bool> predicate)
    {
        foreach (XamlAttribute attribute in element.Attributes)
        {
            if (predicate(attribute.QualifiedName, attribute.Value))
            {
                return true;
            }
        }

        foreach (XamlElement child in element.Children)
        {
            if (!child.IsPropertyElement && AnyAttribute(child, predicate))
            {
                return true;
            }
        }

        return false;
    }

    private static List<string> CollectMembers(DesignerDocument document, string codeWithoutGenerated)
    {
        List<string> members = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        Visit(document.Document.Root, members, seen, codeWithoutGenerated);
        return members;
    }

    private static void Visit(XamlElement element, List<string> members, HashSet<string> seen, string code)
    {
        foreach (XamlAttribute attribute in element.Attributes)
        {
            string name = attribute.QualifiedName;
            string value = attribute.Value;
            if (name.EndsWith("Command", StringComparison.Ordinal))
            {
                string? commandName = ExtractCommandName(value);
                if (commandName is not null && seen.Add(commandName) && !HasExistingMember(code, commandName, eventHandler: false))
                {
                    members.Add(BuildCommandMember(commandName));
                }
            }
            else
            {
                string? handlerName = ExtractEventHandlerName(name, value);
                if (handlerName is not null && seen.Add(handlerName) && !HasExistingMember(code, handlerName, eventHandler: true))
                {
                    members.Add(BuildEventHandlerMember(handlerName));
                }
                else
                {
                    string? bindingPath = ExtractBindingPath(value);
                    if (bindingPath is not null && seen.Add(bindingPath) && !HasExistingMember(code, bindingPath, eventHandler: false))
                    {
                        members.Add(BuildBindingMember(bindingPath, BindingType(PropertyCatalog.GetProperty(element.LocalName, name))));
                    }
                }
            }
        }

        foreach (XamlElement child in element.Children)
        {
            if (!child.IsPropertyElement)
            {
                Visit(child, members, seen, code);
            }
        }
    }

    private static bool HasExistingMember(string code, string name, bool eventHandler)
    {
        string escaped = Regex.Escape(name);
        string pattern = eventHandler
            ? $@"\bvoid\s+{escaped}\s*\("
            : $@"\bICommand\??\s+{escaped}\b|\b{escaped}\s*\{{\s*get";
        return Regex.IsMatch(code, pattern);
    }

    private static string BuildCommandMember(string name)
    {
        return $"public System.Windows.Input.ICommand {name} {{ get; }} = new Microsoft.Maui.Controls.Command((parameter) =>\n"
            + "{\n"
            + $"    // Handle {name} here.\n"
            + "});";
    }

    private static string BuildEventHandlerMember(string name)
    {
        return $"private void {name}(object? sender, EventArgs e)\n"
            + "{\n"
            + "    // Add the event handler logic here.\n"
            + "}";
    }

    private static string BuildBindingMember(string name, string type)
    {
        return type == "string"
            ? $"public string {name} {{ get; set; }} = string.Empty;"
            : $"public {type} {name} {{ get; set; }}";
    }

    private static string BindingType(PropertyDescriptor? descriptor)
    {
        return descriptor?.Kind switch
        {
            PropertyKind.Number => "double",
            PropertyKind.Bool => "bool",
            PropertyKind.Color => "Microsoft.Maui.Graphics.Color",
            PropertyKind.Thickness => "Microsoft.Maui.Thickness",
            PropertyKind.ImageSource => "Microsoft.Maui.Controls.ImageSource",
            _ => "string",
        };
    }

    private static string BuildBlock(List<string> members, string indent)
    {
        if (members.Count == 0)
        {
            return string.Empty;
        }

        StringBuilder builder = new();
        builder.Append(indent).Append(StartMarker).Append('\n');
        foreach (string member in members)
        {
            foreach (string line in member.Split('\n'))
            {
                builder.Append(indent).Append(line).Append('\n');
            }

            builder.Append('\n');
        }

        builder.Append(indent).Append(EndMarker);
        return builder.ToString();
    }

    private static string DetectMemberIndent(string text)
    {
        int closeBrace = FindClassClosingBrace(text);
        if (closeBrace < 0)
        {
            return "    ";
        }

        int lineStart = text.LastIndexOf('\n', closeBrace - 1) + 1;
        string indent = text[lineStart..closeBrace];
        return indent + "    ";
    }

    private static int FindClassClosingBrace(string text)
    {
        int classIndex = text.IndexOf("class ", StringComparison.Ordinal);
        if (classIndex < 0)
        {
            return -1;
        }

        int openBrace = text.IndexOf('{', classIndex);
        if (openBrace < 0)
        {
            return -1;
        }

        int depth = 0;
        for (int i = openBrace; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                depth++;
            }
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static string InsertBlock(string text, string block)
    {
        int closeBrace = FindClassClosingBrace(text);
        if (closeBrace < 0)
        {
            return text;
        }

        int lineStart = text.LastIndexOf('\n', closeBrace - 1) + 1;
        string before = text[..lineStart].TrimEnd();
        string after = text[lineStart..];
        return before + "\n\n" + block + "\n" + after;
    }

    private static bool TryFindGeneratedRange(string text, out int start, out int end)
    {
        int markerStart = text.IndexOf(StartMarker, StringComparison.Ordinal);
        if (markerStart < 0)
        {
            start = -1;
            end = -1;
            return false;
        }

        int markerEnd = text.IndexOf(EndMarker, markerStart, StringComparison.Ordinal);
        if (markerEnd < 0)
        {
            start = -1;
            end = -1;
            return false;
        }

        start = text.LastIndexOf('\n', markerStart - 1) + 1;
        int endLine = text.IndexOf('\n', markerEnd);
        end = endLine < 0 ? text.Length : endLine + 1;
        return true;
    }

    private static string RemoveGeneratedBlock(string text)
    {
        return TryFindGeneratedRange(text, out int start, out int end)
            ? text[..start] + text[end..]
            : text;
    }

    private static string RemoveMethod(string text, string name)
    {
        Match match = Regex.Match(text, $@"(?m)^[ \t]*(?:(?:public|private|protected|internal|static|async|virtual|override|sealed|partial)\s+)*void\s+{Regex.Escape(name)}\s*\(");
        if (!match.Success)
        {
            return text;
        }

        int openBrace = text.IndexOf('{', match.Index + match.Length);
        int closeBrace = openBrace < 0 ? -1 : FindMatchingBrace(text, openBrace);
        if (closeBrace < 0)
        {
            return text;
        }

        int lineStart = text.LastIndexOf('\n', match.Index - 1) + 1;
        int lineEnd = text.IndexOf('\n', closeBrace);
        lineEnd = lineEnd < 0 ? text.Length : lineEnd + 1;
        if (lineEnd < text.Length && text[lineEnd] == '\n')
        {
            lineEnd++;
        }

        return text[..lineStart] + text[lineEnd..];
    }

    private static string RemoveProperty(string text, string name)
    {
        Match match = Regex.Match(text, $@"(?m)^[ \t]*(?:(?:public|private|protected|internal|static|virtual|override|sealed)\s+)*(?:System\.Windows\.Input\.)?ICommand\??\s+{Regex.Escape(name)}\s*\{{");
        if (!match.Success)
        {
            return text;
        }

        int openBrace = match.Index + match.Length - 1;
        int closeBrace = FindMatchingBrace(text, openBrace);
        if (closeBrace < 0)
        {
            return text;
        }

        int end = closeBrace;
        int next = closeBrace + 1;
        while (next < text.Length && char.IsWhiteSpace(text[next]))
        {
            next++;
        }

        if (next < text.Length && text[next] == '=')
        {
            int depth = 0;
            for (int i = next; i < text.Length; i++)
            {
                if (text[i] is '{' or '(')
                {
                    depth++;
                }
                else if (text[i] is '}' or ')')
                {
                    depth--;
                }
                else if (text[i] == ';' && depth == 0)
                {
                    end = i;
                    break;
                }
            }
        }

        int lineStart = text.LastIndexOf('\n', match.Index - 1) + 1;
        int lineEnd = text.IndexOf('\n', end);
        lineEnd = lineEnd < 0 ? text.Length : lineEnd + 1;
        if (lineEnd < text.Length && text[lineEnd] == '\n')
        {
            lineEnd++;
        }

        return text[..lineStart] + text[lineEnd..];
    }

    private static int FindMatchingBrace(string text, int openBrace)
    {
        int depth = 0;
        for (int i = openBrace; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                depth++;
            }
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }
}
