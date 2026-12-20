# MAUI Designer

A visual designer for .NET MAUI XAML pages in **Visual Studio 2026** and
**JetBrains Rider**.

The design follows the architecture of the WinUI designer
([0x5bfa/WinUIDesigner](https://github.com/0x5bfa/WinUIDesigner)), but this
project supports **only .NET MAUI**. The toolbox contains MAUI controls only.

Author: **Paul F. Johnson**  
Licence: **DILLIGAF** (see [LICENSE](LICENSE))

## Features

- Live layout canvas for MAUI `ContentPage` XAML. It shows project images from `Resources/Images`.
- MAUI-only toolbox with 48 controls and layouts.
- Free placement on the canvas. Drag a control from the toolbox to a point on the screen, or drag a selected control to move it. The position writes to the `.xaml` file as `TranslationX` and `TranslationY`, or as `AbsoluteLayout.LayoutBounds` inside an `AbsoluteLayout`.
- Property grid with validation for the selected control. `BindingContext` and `Resources` are available on all controls, including the base page. Each bindable property shows both a value box and a **Binding** box. A binding such as `{Binding Progress}` writes to the XAML file and adds a typed property to the code-behind. `Progress` accepts a binding or a number from 0 to 1.
- `Command` and `CommandParameter` boxes for controls that use them (`Button`, `ImageButton`, `SearchBar`, and `RefreshView`).
- **Events and Animation** tab for the selected control. It shows `Clicked`, `Command`, `CommandParameter`, and other event rows, then an Animation section with all MAUI `ViewExtensions` animations (FadeTo, TranslateTo, RotateTo, RotateXTo, RotateYTo, ScaleTo, ScaleXTo, ScaleYTo, RelScaleTo, RelRotateTo, LayoutTo, CancelAnimations), duration, easing, and a canvas Preview button. Empty boxes start empty and show only values from the XAML file. A removed event or command row stays visible and empty.
- Code-behind boilerplate in the `.xaml.cs` file for events, commands, and property bindings. The designer adds handler methods, `ICommand` properties, and typed binding properties in a marked block. The designer removes them when the event, command, or binding is removed.
- Inspector tabs in this order: **Outline**, **Properties**, **Events and Animation**, **XAML**. The **XAML** tab shows read-only XAML for the current state.
- Changes write back to the `.xaml` file automatically. Undo, redo, delete, and the Save button are still available.
- Selecting a XAML file opens the designer by default in both IDEs. The **Settings** page has **Show designer when a XAML file is selected** (on) and **Open plain XAML file** (on, so the order is XAML then designer). In Rider: **Settings > Tools > MAUI Designer**. In Visual Studio: **Tools > Options > MAUI Designer > General**.
- Implicit MAUI namespaces are supported (`x:Class` without an `xmlns` line).

## Requirements

- .NET 11 SDK and runtime.
- JetBrains Rider 2026.3 (build 263) for the Rider plugin.
- Visual Studio 2026 (18.12 or later) for the VSIX extension.
- Microsoft Edge WebView2 Runtime on Windows (installed with Visual Studio).

## Install

Ready-to-install packages are in `dist/`:

- `dist/MauiDesigner.Rider-1.1.0.zip`
- `dist/MauiDesigner.Vsix.vsix` (version 1.1.0)

See [dist/README.md](dist/README.md) for package details and checksums.

### Rider

```bash
./installers/install-rider.sh
```

Or use **Settings > Plugins > Install Plugin from Disk** and select the ZIP.
Restart Rider after the install.

### Visual Studio 2026

Close Visual Studio, then run in PowerShell:

```powershell
.\installers\install-vs2026.ps1
```

Or double-click `dist/MauiDesigner.Vsix.vsix`.

See [installers/README.md](installers/README.md) for details.

## Use

1. Open a .NET MAUI project and a `.xaml` page.
2. In Rider, click **Preview** in the bar at the top of the XAML editor, or use **Tools > Open MAUI Designer** (also in the editor right-click menu). If the designer tool window is closed, click **Preview** to reopen it.
   In Visual Studio 2026, use **Tools > MAUI Designer > Open MAUI Designer**.
   It opens as a docked tab beside the XAML editor.
3. The designer tool window opens with the page loaded. Use **Open current
   XAML** in the tool window toolbar to reload the active XAML file.
4. Drag controls from the toolbox to the place you want on the screen. Drag a
   selected control to move it. The position writes to the `.xaml` file.
   Edit properties, events, commands, and animations. Changes write to the
   XAML file automatically.

## Documentation

- [User Guide](docs/USER-GUIDE.md): install, open, edit, events and animation,
  code-behind, images, shortcuts, and troubleshooting.
- [Developer Guide](docs/DEVELOPER-GUIDE.md): architecture, build and test steps,
  code-behind generation, and release check list.
- [Installer Guide](installers/README.md): install and rebuild details.

## Architecture

The project has three parts:

- **MauiDesigner.Core** (`net11.0`): XAML parser and writer, document model,
  MAUI toolbox catalog, property catalog and validation, layout engine, design
  surface, undo/redo, and the protocol DTOs.
- **MauiDesigner.Surface** (`net11.0`, ASP.NET Core): a local web server and
  web UI that shows the designer. It runs as a separate process.
- **IDE hosts**:
  - `MauiDesigner.Rider`: Java plugin with a JCEF tool window. It starts the
    surface process and shows it in Rider.
  - `MauiDesigner.Vsix`: Visual Studio 2026 extension (`.NET Framework 4.7.2`)
    with a WPF tool window docked as a document tab and WebView2. It starts
    the surface process and shows it in Visual Studio.

The surface process listens on `127.0.0.1` on a free port. The host passes the
XAML file path with `--file`.

## Build from source

```bash
# Build and test the core and surface
dotnet build MauiDesigner.slnx
dotnet test tests/MauiDesigner.Core.Tests/MauiDesigner.Core.Tests.csproj

# Build the Rider plugin (macOS/Linux)
./installers/build-rider.sh

# Build the Visual Studio 2026 extension (Windows)
.\installers\build-vsix.ps1
```

The Rider build needs Rider at `/Applications/Rider.app` (macOS) or set
`RIDER_PATH`. The VSIX build needs Visual Studio 2026 and MSBuild on Windows.

## Tests and coverage

The xunit test project is `tests/MauiDesigner.Core.Tests`. It has 269 tests and
enforces 100% line coverage for `MauiDesigner.Core` with coverlet.

```bash
dotnet test tests/MauiDesigner.Core.Tests/MauiDesigner.Core.Tests.csproj
```

Coverage results are written to `coverage/coverage.cobertura.xml`.

## Tested on

- Rider 2026.3 on macOS (Apple silicon): plugin loads, tool window opens, the
  surface starts, and the designer UI shows the sample page.
- Visual Studio 2026 18.12.2 on Windows 11 (Parallels VM): extension installs,
  the package loads, **Tools > MAUI Designer > Open MAUI Designer** opens the
  designer as a docked tab, the surface starts, and the designer UI shows the
  sample page.

## Project layout

```
src/MauiDesigner.Core/       Core model, parser, layout, protocol
src/MauiDesigner.Surface/    ASP.NET Core server and web UI
src/MauiDesigner.Rider/      JetBrains Rider plugin (Java, Gradle)
src/MauiDesigner.Vsix/       Visual Studio 2026 extension (C#, WPF, WebView2)
tests/MauiDesigner.Core.Tests/ xunit tests
samples/MauiDesigner.SampleApp/ Sample .NET MAUI app
installers/                  Install and build scripts
docs/                        User and developer guides
dist/                        Built plugin packages and package README
```

## Licence and notices

This project uses the DILLIGAF licence. See [LICENSE](LICENSE) and
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
