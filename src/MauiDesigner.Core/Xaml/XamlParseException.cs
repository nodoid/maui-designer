namespace MauiDesigner.Core.Xaml;

/// <summary>Thrown when XAML text cannot be parsed.</summary>
public sealed class XamlParseException : Exception
{
    public XamlParseException(string message) : base(message)
    {
    }

    public XamlParseException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
