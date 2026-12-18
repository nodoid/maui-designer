using System.Text;
using MauiDesigner.Core.Toolbox;
using MauiDesigner.Core.Xaml;

namespace MauiDesigner.Core.Document;

/// <summary>An editable MAUI XAML document with selection and undo/redo.</summary>
public sealed class DesignerDocument
{
    private readonly Stack<IDesignerCommand> _undo = new();
    private readonly Stack<IDesignerCommand> _redo = new();

    public DesignerDocument(XamlDocument document, string? filePath = null)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
        FilePath = filePath;
        Selected = document.Root;
    }

    public XamlDocument Document { get; }

    public string? FilePath { get; private set; }

    public XamlElement? Selected { get; private set; }

    public bool IsDirty { get; private set; }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public event EventHandler? Changed;

    public static DesignerDocument Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A file path is required.", nameof(path));
        }

        string fullPath = Path.GetFullPath(path);
        XamlDocument document = XamlDocument.Parse(File.ReadAllText(fullPath));
        return new DesignerDocument(document, fullPath);
    }

    public static DesignerDocument CreateNew(string pageName = "MainPage")
    {
        XamlElement root = new("ContentPage", XamlNamespaces.Maui);
        root.AddNamespaceDeclaration(string.Empty, XamlNamespaces.Maui);
        root.AddNamespaceDeclaration("x", XamlNamespaces.Xaml);
        root.SetAttribute("x:Class", $"MauiDesignerApp.{pageName}");
        XamlElement layout = ToolboxCatalog.CreateElement("VerticalStackLayout");
        layout.SetAttribute("Padding", "20");
        XamlElement label = ToolboxCatalog.CreateElement("Label");
        label.SetAttribute("Text", "Hello, .NET MAUI!");
        layout.AddChild(label);
        root.AddChild(layout);
        return new DesignerDocument(new XamlDocument(root));
    }

    public void Save()
    {
        if (string.IsNullOrEmpty(FilePath))
        {
            throw new InvalidOperationException("The document has no file path. Use SaveAs.");
        }

        SaveAs(FilePath);
    }

    public void SaveAs(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A file path is required.", nameof(path));
        }

        string fullPath = Path.GetFullPath(path);
        File.WriteAllText(fullPath, Document.ToXaml(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        FilePath = fullPath;
        IsDirty = false;
        RaiseChanged();
    }

    public XamlElement InsertElement(XamlElement parent, string typeName, int? index = null)
    {
        ArgumentNullException.ThrowIfNull(parent);
        if (!IsInDocument(parent))
        {
            throw new InvalidOperationException("The parent element is not part of this document.");
        }

        XamlElement element = ToolboxCatalog.CreateElement(typeName);
        int targetIndex = index ?? parent.Children.Count;
        Execute(new InsertCommand(parent, element, targetIndex));
        Selected = element;
        return element;
    }

    public bool RemoveElement(XamlElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (ReferenceEquals(element, Document.Root) || element.Parent is null)
        {
            return false;
        }

        XamlElement parent = element.Parent;
        Execute(new RemoveCommand(parent, element));
        if (Selected is not null && (ReferenceEquals(Selected, element) || IsDescendantOf(Selected, element)))
        {
            Selected = parent;
        }

        return true;
    }

    public bool MoveElement(XamlElement element, XamlElement newParent, int index)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(newParent);
        if (ReferenceEquals(element, Document.Root) || element.Parent is null)
        {
            return false;
        }

        if (!IsInDocument(newParent) || ReferenceEquals(newParent, element) || IsDescendantOf(newParent, element))
        {
            return false;
        }

        XamlElement oldParent = element.Parent;
        int oldIndex = oldParent.IndexOfChild(element);
        int targetIndex = Math.Clamp(index, 0, newParent.Children.Count);
        if (ReferenceEquals(oldParent, newParent))
        {
            if (targetIndex == oldIndex)
            {
                return false;
            }

            if (targetIndex > oldIndex)
            {
                targetIndex--;
            }
        }

        Execute(new MoveCommand(element, oldParent, oldIndex, newParent, targetIndex));
        return true;
    }

    public bool SetProperty(XamlElement element, string name, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A property name is required.", nameof(name));
        }

        string attributeName = name == "Name" ? "x:Name" : name;
        string? normalized = string.IsNullOrEmpty(value) ? null : value;
        string? oldValue = element.GetAttribute(attributeName);
        if (string.Equals(oldValue, normalized, StringComparison.Ordinal))
        {
            return false;
        }

        Execute(new SetAttributesCommand(element, [(attributeName, oldValue, normalized)]));
        return true;
    }

    public bool SetProperties(XamlElement element, IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(values);
        List<(string Name, string? OldValue, string? NewValue)> changes = [];
        foreach (KeyValuePair<string, string?> pair in values)
        {
            string attributeName = pair.Key == "Name" ? "x:Name" : pair.Key;
            string? normalized = string.IsNullOrEmpty(pair.Value) ? null : pair.Value;
            string? oldValue = element.GetAttribute(attributeName);
            if (!string.Equals(oldValue, normalized, StringComparison.Ordinal))
            {
                changes.Add((attributeName, oldValue, normalized));
            }
        }

        if (changes.Count == 0)
        {
            return false;
        }

        Execute(new SetAttributesCommand(element, changes));
        return true;
    }

    public bool RenameElement(XamlElement element, string? name) => SetProperty(element, "x:Name", name);

    public void Select(XamlElement? element)
    {
        if (element is not null && !IsInDocument(element))
        {
            throw new InvalidOperationException("The element is not part of this document.");
        }

        if (ReferenceEquals(Selected, element))
        {
            return;
        }

        Selected = element;
        RaiseChanged();
    }

    public bool Undo()
    {
        if (_undo.Count == 0)
        {
            return false;
        }

        IDesignerCommand command = _undo.Pop();
        command.Undo();
        _redo.Push(command);
        IsDirty = true;
        ValidateSelection();
        RaiseChanged();
        return true;
    }

    public bool Redo()
    {
        if (_redo.Count == 0)
        {
            return false;
        }

        IDesignerCommand command = _redo.Pop();
        command.Execute();
        _undo.Push(command);
        IsDirty = true;
        ValidateSelection();
        RaiseChanged();
        return true;
    }

    public bool IsInDocument(XamlElement element)
    {
        for (XamlElement? current = element; current is not null; current = current.Parent)
        {
            if (ReferenceEquals(current, Document.Root))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsDescendantOf(XamlElement candidate, XamlElement ancestor)
    {
        for (XamlElement? current = candidate.Parent; current is not null; current = current.Parent)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private void Execute(IDesignerCommand command)
    {
        command.Execute();
        _undo.Push(command);
        _redo.Clear();
        IsDirty = true;
        RaiseChanged();
    }

    private void ValidateSelection()
    {
        if (Selected is not null && !IsInDocument(Selected))
        {
            Selected = Document.Root;
        }
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private interface IDesignerCommand
    {
        void Execute();

        void Undo();
    }

    private sealed class InsertCommand(XamlElement parent, XamlElement element, int index) : IDesignerCommand
    {
        public void Execute() => parent.AddChild(element, index);

        public void Undo() => parent.RemoveChild(element);
    }

    private sealed class RemoveCommand(XamlElement parent, XamlElement element) : IDesignerCommand
    {
        private int _index;

        public void Execute()
        {
            _index = parent.IndexOfChild(element);
            parent.RemoveChild(element);
        }

        public void Undo() => parent.AddChild(element, _index);
    }

    private sealed class MoveCommand(XamlElement element, XamlElement oldParent, int oldIndex, XamlElement newParent, int newIndex) : IDesignerCommand
    {
        public void Execute()
        {
            oldParent.RemoveChild(element);
            newParent.AddChild(element, newIndex);
        }

        public void Undo()
        {
            newParent.RemoveChild(element);
            oldParent.AddChild(element, oldIndex);
        }
    }

    private sealed class SetAttributesCommand(XamlElement element, IReadOnlyList<(string Name, string? OldValue, string? NewValue)> changes) : IDesignerCommand
    {
        public void Execute()
        {
            foreach ((string name, string? _, string? newValue) in changes)
            {
                element.SetAttribute(name, newValue);
            }
        }

        public void Undo()
        {
            foreach ((string name, string? oldValue, string? _) in changes)
            {
                element.SetAttribute(name, oldValue);
            }
        }
    }
}
