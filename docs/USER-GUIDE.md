# MAUI Designer User Guide

MAUI Designer is a visual designer for .NET MAUI XAML pages. It works in
**JetBrains Rider 2026.3** and **Visual Studio 2026**.

Author: **Paul F. Johnson**  
Licence: **DILLIGAF**

## Requirements

- .NET 11 SDK and runtime.
- JetBrains Rider 2026.3 (build 263) for the Rider plugin.
- Visual Studio 2026 (18.12 or later) for the VSIX extension.
- Microsoft Edge WebView2 Runtime on Windows. Visual Studio usually installs it.

The designer starts a small local web server. It listens only on
`127.0.0.1` and finds a free port automatically.

## Install

Ready-to-install packages are in `dist/`:

- `MauiDesigner.Rider-1.0.0.zip`
- `MauiDesigner.Vsix.vsix` (version 1.0.3)

### Rider on macOS or Linux

Run this from the repository root:

```bash
./installers/install-rider.sh
```

Or use **Settings > Plugins > Install Plugin from Disk** and select
`dist/MauiDesigner.Rider-1.0.0.zip`.

Restart Rider after the install.

### Visual Studio 2026 on Windows

Close Visual Studio first. Then run in PowerShell:

```powershell
.\installers\install-vs2026.ps1
```

Or double-click `dist/MauiDesigner.Vsix.vsix` and use the installer.

## Open the designer

### Rider

Open a `.xaml` page in a MAUI project.

- Click **Preview** in the **MAUI Designer** bar at the top of the XAML editor.
- Or use **Tools > Open MAUI Designer**.
- Or right-click in the editor and select **Open MAUI Designer**.

If the designer tool window is closed, click **Preview** to open it again.
The **Preview** button starts a fresh view of the file on disk.

By default, selecting a `.xaml` file opens the designer. To change this, open
**Settings > Tools > MAUI Designer**. These options are on by default:

- **Show designer when a XAML file is selected**: open the designer when you
  select a XAML file.
- **Open plain XAML file**: open the XAML file in the editor first, then open
  the designer. The order is XAML then designer.

Rider also loads the active XAML file when you select a `.xaml` file and when
the tool window opens at startup.

### Visual Studio 2026

Open a `.xaml` page. By default, the designer opens as a new docked tab in
the editor area, after the XAML file. You can also use **Tools > MAUI
Designer > Open MAUI Designer**.

To change the automatic open, open **Tools > Options > MAUI Designer >
General**. These options are on by default:

- **Show designer when a XAML file is selected**: open the designer tab when
  a XAML file is selected.
- **Open plain XAML file**: open the XAML document first, then the designer.
  The order is XAML then designer.

Close the tab and select the XAML file again, or use the menu command, to
reopen it.

## Designer layout

- **Toolbar**: Undo, Redo, Delete, Save, device size selector, file path, and
  save state. The device selector changes the preview size.
- **Toolbox** (left): MAUI controls and layouts. Drag a control onto the
  canvas, or click a control to add it under the selected container.
- **Canvas** (middle): live layout preview. Click a control to select it.
  Drag it to move it on the screen. Use the corner handles to resize it.
- **Inspector** (right): four tabs in this order:
  - **Outline**: page tree. Click a row to select that control.
  - **Properties**: property boxes for the selected control, with validation.
    `BindingContext` and `Resources` are available for all controls, including
    the base page. `Is*` properties accept `True`, `False`, or a binding such
    as `{Binding IsBusy}`.
  - **Events and Animation**: event, command, and command parameter boxes,
    then animation options.
  - **XAML**: read-only XAML for the current state.

The layout is the same in Visual Studio and Rider. In a narrow tool window, all
three columns stay side by side: the **Toolbox** on the left, the preview in the
middle, and the **Inspector** tabs on the right. The columns become thinner to
fit the window.

Drag the thin line between the preview and the Toolbox, or between the preview
and the Inspector, to change the width of the columns. The preview area gets
wider or narrower. Double-click the line to reset the width. The designer keeps
the widths for the next time you open it.

## Place controls on the screen

Drag a control from the **Toolbox** and drop it on the canvas. The control
lands at the drop point. You can drop it on empty canvas space or on another
layout.

Drag a selected control on the canvas to move it. The canvas snaps it to
layout edges and other controls when it is close.

The position writes to the `.xaml` file:

- In most layouts, the designer adds or changes `TranslationX` and
  `TranslationY` on the control.
- Inside an `AbsoluteLayout`, the designer changes
  `AbsoluteLayout.LayoutBounds="x,y,width,height"` instead.

The `.xaml.cs` file does not contain position code. The position is in the
`.xaml` file.

Resize a control with the corner handles. The designer writes `WidthRequest`
and `HeightRequest` to the `.xaml` file. If you resize from the top or left
handle, the designer also changes the position so the opposite corner stays
in place.

You can also type `TranslationX` and `TranslationY` in the **Properties** tab.

## Edit properties

1. Select a control on the canvas or in the outline.
2. Edit a box in the **Properties** tab.
3. Press Enter or click away from the box to apply the value.

The designer validates values. For example, a number box rejects text.

Every bindable property shows a value box and a **Binding** box. Tick
**Binding** to enter a binding, such as `{Binding IsBusy}`. The value box is
disabled while the binding is used. Clear the **Binding** box or untick
**Binding** to use the value box again. You can type the path alone, such as
`IsBusy`, and the designer adds `{Binding ...}` for you.

For example, `Progress` shows a number box and a Binding box. Enter a number
from 0 to 1, or enter a binding such as `{Binding DownloadProgress}`.

The binding value is saved in the XAML file. The designer also adds a property
for the binding path to the code-behind.

The XAML file on disk is saved automatically after each change, including
placement, moves, and resizes. Undo and redo also write the file.

## Events and Animation

The **Events and Animation** tab shows event and command rows for the
selected control, then an **Animation** section.

- Event, command, and command parameter boxes show only values from the XAML
  file. Empty boxes have no placeholder text.
- The **Animation** list has all MAUI `ViewExtensions` animations: `FadeTo`,
  `TranslateTo`, `RotateTo`, `RotateXTo`, `RotateYTo`, `ScaleTo`, `ScaleXTo`,
  `ScaleYTo`, `RelScaleTo`, `RelRotateTo`, `LayoutTo`, and `CancelAnimations`.
- The Animation boxes start empty. Select an animation, then enter the target
  value, duration in milliseconds, and easing.
- Click **Preview** to play the animation on the selected control on the
  canvas. Click **Reset** to remove the preview.
- The animation preview changes the canvas only. It does not change the XAML
  file.

- Each control shows its main event boxes. For example, `Button` shows
  `Clicked`, `Pressed`, and `Released`. A page shows `Appearing`,
  `Disappearing`, `Loaded`, and `Unloaded`.
- Controls that support a command show `Command` and `CommandParameter`.
  `SearchBar` shows `SearchCommand` and `SearchCommandParameter`.
- Other event attributes from the XAML file also appear.
- If you remove an event or command, its row stays in the tab and becomes
  empty. You can type a new name in the same row.
- Type a handler name or command name and press Enter or click away to apply
  it.

You can also edit `Command` and `CommandParameter` in the **Properties** tab.
The **Events and Animation** tab shows the same values.

## Code-behind generation

When you set an event or command, the designer updates the paired `.xaml.cs`
file.

The generated code is inside a marked block:

```csharp
// <MAUI Designer generated>
public System.Windows.Input.ICommand SaveCommand { get; } = new Microsoft.Maui.Controls.Command((parameter) =>
{
    // Handle SaveCommand here.
});

private void OnClicked(object? sender, EventArgs e)
{
    // Add the event handler logic here.
}
// </MAUI Designer generated>
```

Rules:

- A command value can be a plain name such as `SaveCommand`, or a binding such
  as `{Binding SaveCommand}` or `{Binding Path=SaveCommand}`.
- A property binding such as `{Binding Progress}` adds a typed property to the
  code-behind, for example `public double Progress { get; set; }`.
- When you remove or change a binding, the old bound property is removed from
  the code-behind.
- The command name must be a valid C# identifier.
- An event value must be a valid C# identifier, such as `OnClicked`.
- If a handler or command already exists outside the marked block, the
  designer does not add a second one.
- When you remove or rename an event, the old handler method is removed from
  the code-behind.
- When you remove or rename a command, the old `ICommand` property is removed
  from the code-behind.
- If the event or command is still used by another control, the designer keeps
  the handler or property.
- The designer uses `EventArgs` for all generated event handlers. C# accepts
  this for MAUI events that use a derived event argument type.

Example: select a `Button` and type `OnCounterClicked` in the `Clicked` row.
The designer writes `private void OnCounterClicked(object? sender, EventArgs e)`
to the page code-behind. Clear the row and the method is removed.

## Images

The canvas shows images from the project. The `/api/image` endpoint looks for
the image in these places:

- The folder of the XAML file.
- The project folder.
- `Resources/Images`.
- `Resources/Raw`.
- Any other folder in the project, except `bin`, `obj`, `.git`, `.vs`, and
  `.idea`.

If the image cannot be found, the canvas shows a placeholder.

## Keyboard shortcuts

Inside the designer web view:

- `Ctrl/Cmd+Z`: Undo.
- `Ctrl/Cmd+Shift+Z` or `Ctrl/Cmd+Y`: Redo.
- `Ctrl/Cmd+S`: Save (changes already save automatically).
- `Delete` or `Backspace`: Delete the selected control.

## Undo, redo, and delete

Use the toolbar buttons or the shortcuts. The root page cannot be deleted.

## Troubleshooting

### The Rider tool window is closed

Click **Preview** in the bar at the top of the XAML editor. You can also use
**Tools > Open MAUI Designer** or the editor right-click menu.

### The Visual Studio designer tab is closed

Use **Tools > MAUI Designer > Open MAUI Designer** again. The designer opens
in a docked tab beside the XAML editor.

### The designer does not open in Rider

- Check that the open file has a `.xaml` extension and is in a MAUI project.
- Check that the project file contains `UseMaui` or `Microsoft.Maui`.
- Check that the .NET 11 runtime is installed. Run `dotnet --info`.
- Check that JCEF is available in Rider. The plugin shows a message if JCEF is
  missing.

### The designer is blank in Visual Studio 2026

- Check that the WebView2 Runtime is installed.
- Check that the .NET 11 runtime is installed.
- Open a `.xaml` file first, then run **Tools > MAUI Designer > Open MAUI
  Designer**.

### The XAML file does not change

The designer saves after each change. Check that the file is not read-only and
that you have write permission for the project folder.

### An image does not show

Check the image name in the `Source` or `ImageSource` attribute. The file must
be in the project. Build action settings do not matter for the canvas preview.

### Code-behind does not change

- Use a valid C# identifier for the event handler or command name.
- Check that the `.xaml.cs` file is in the same folder as the `.xaml` file and
  has the same base name.
- Check that the `.xaml.cs` file is not read-only.

## Uninstall

### Rider

Use **Settings > Plugins > Installed**, find **MAUI Designer**, and uninstall
it. Or delete the plugin folder under
`~/Library/Application Support/JetBrains/Rider2026.3/plugins/MauiDesigner.Rider`
(macOS) or `~/.local/share/JetBrains/...` (Linux).

### Visual Studio 2026

Use **Extensions > Manage Extensions**, find **MAUI Designer**, and uninstall
it. Or run the VSIX Installer and choose **Uninstall**.
