namespace MauiDesigner.Core.Xaml;

/// <summary>Base type for nodes that can appear inside a XAML element.</summary>
public abstract class XamlNode
{
    public XamlElement? Parent { get; internal set; }
}

/// <summary>Text content of an element.</summary>
public sealed class XamlText : XamlNode
{
    public XamlText(string value)
    {
        Value = value ?? string.Empty;
    }

    public string Value { get; set; }
}

/// <summary>An XML comment.</summary>
public sealed class XamlComment : XamlNode
{
    public XamlComment(string value)
    {
        Value = value ?? string.Empty;
    }

    public string Value { get; set; }
}
