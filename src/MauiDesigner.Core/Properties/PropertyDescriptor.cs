namespace MauiDesigner.Core.Properties;

/// <summary>The editor kind for a MAUI property.</summary>
public enum PropertyKind
{
    String,
    Number,
    Bool,
    Color,
    Enum,
    Thickness,
    GridLength,
    ImageSource,
    Command,
}

/// <summary>Metadata for one editable MAUI property.</summary>
public sealed record PropertyDescriptor(
    string Name,
    PropertyKind Kind,
    string DefaultValue,
    string Category,
    IReadOnlyList<string>? EnumValues = null);
