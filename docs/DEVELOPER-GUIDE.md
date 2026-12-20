# MAUI Designer Developer Guide

This guide explains how to build, test, and change the MAUI Designer project.

## Project layout

```
src/MauiDesigner.Core/          Core model, XAML parser/writer, layout, protocol, code generation
src/MauiDesigner.Surface/       ASP.NET Core local server and web UI
src/MauiDesigner.Rider/         JetBrains Rider plugin (Java, Gradle, JCEF)
src/MauiDesigner.Vsix/          Visual Studio 2026 extension (C#, WPF, WebView2)
tests/MauiDesigner.Core.Tests/  xunit tests with coverlet
samples/MauiDesigner.SampleApp/ Sample .NET MAUI app
installers/                     Install and build scripts
docs/                           User and developer guides
dist/                           Built plugin packages
```

## Architecture

1. **IDE host** (Rider plugin or VSIX) finds the active `.xaml` file.
2. The host starts `MauiDesigner.Surface.dll` with `--port`, `--no-browser`,
   and `--file`.
3. The surface process hosts an ASP.NET Core app on `127.0.0.1`.
4. The host shows the URL in a JCEF browser (Rider) or WebView2 (Visual
   Studio).
5. The web UI sends JSON messages to `/api/*` endpoints.
6. `DesignerSession` in Core handles each message. It owns the document,
   layout surface, undo stack, and ID map.
7. After a document change, the session saves the `.xaml` file and updates
   code-behind through `CodeBehindGenerator`.

### Core parts

- `Xaml/XamlParser.cs`, `XamlWriter.cs`: read and write XAML, including
  implicit MAUI namespaces.
- `Document/DesignerDocument.cs`: document model and undo/redo commands.
- `Layout/LayoutEngine.cs`: computes bounds for the canvas and applies `TranslationX` and `TranslationY`.
- `Interaction/DesignSurface.cs`: move, resize, placement, hit test, and snap lines. Moves write `TranslationX`/`TranslationY`, or `AbsoluteLayout.LayoutBounds` for children of an `AbsoluteLayout`.
- `Properties/PropertyCatalog.cs`: property metadata and validation.
- `Toolbox/ToolboxCatalog.cs`: MAUI controls and default properties.
- `CodeGen/CodeBehindGenerator.cs`: generates and removes event handlers and
  `ICommand` properties in `.xaml.cs`.
- `Protocol/DesignerSession.cs`: message handling and auto-save.

### Surface endpoints

- `GET /api/health`
- `GET /api/state`
- `GET /api/toolbox`
- `GET /api/image?source=...`
- `GET /api/snaplines`
- `POST /api/open`, `/api/save`, `/api/select`, `/api/insert`, `/api/remove`
- `POST /api/move`, `/api/moveBy`, `/api/resize`, `/api/property`
- `POST /api/viewport`, `/api/hitTest`, `/api/undo`, `/api/redo`, `/api/message`

## Build and test

```bash
# Build the core, surface, and tests
dotnet build MauiDesigner.slnx

# Run the tests. The build fails if Core line coverage is below 100%.
dotnet test tests/MauiDesigner.Core.Tests/MauiDesigner.Core.Tests.csproj

# Check the web UI script
node --check src/MauiDesigner.Surface/wwwroot/app.js
```

Coverage is written to `coverage/coverage.cobertura.xml`.

## Build the Rider plugin

On macOS or Linux:

```bash
./installers/build-rider.sh
./installers/install-rider.sh
```

The build publishes `MauiDesigner.Surface` into `src/MauiDesigner.Rider/surface`
and runs Gradle. The ZIP is copied to
`dist/MauiDesigner.Rider-1.0.0.zip`.

Set `RIDER_PATH` if Rider is not at `/Applications/Rider.app`.

## Build the Visual Studio 2026 extension

On Windows, from a PowerShell prompt in the repository root:

```powershell
.\installers\build-vsix.ps1
```

The build publishes `MauiDesigner.Surface` into `src/MauiDesigner.Vsix/surface`,
runs MSBuild, and copies the VSIX to `dist/MauiDesigner.Vsix.vsix`.

## Version numbers

- Rider plugin version: `src/MauiDesigner.Rider/build.gradle.kts` (`version`).
- VSIX version: `src/MauiDesigner.Vsix/MauiDesigner.Vsix.csproj` (`Version`)
  and `source.extension.vsixmanifest` (`Identity Version`).

Keep the ZIP name in `installers/build-rider.sh` and the README in sync with
the Rider plugin version.

## Code-behind generation

`CodeBehindGenerator` reads event and command attributes from the current
document:

- Commands are attributes whose name ends with `Command`. The value can be a
  plain identifier or `{Binding Name}` / `{Binding Path=Name}`.
- Events are attributes whose name is in the known event set. The value must
  be a C# identifier.
- Generated members go in a marked block before the closing brace of the class:
  `// <MAUI Designer generated>` and `// </MAUI Designer generated>`.
- Existing members outside the marked block are not duplicated.
- When an event, command, or binding is changed or removed, `Sync` removes the
  old member if no other attribute uses it, then regenerates the block.
- Property bindings use `CodeBehindGenerator.ExtractBindingPath` and add typed
  properties in the generated block based on the property descriptor.

`DesignerSession` calls `Sync` on `SetProperty`, and calls `Generate` on
remove, undo, and redo. All document changes call `SaveAfterChange`, which
writes the `.xaml` file when the document has a file path.

Placement works through `InsertElementRequest.X` and `Y`. They are the center
point of the new control on the canvas. `DesignSurface.PlaceSelected` turns
the point into `TranslationX`/`TranslationY` (or `AbsoluteLayout.LayoutBounds`
in an `AbsoluteLayout`). `ResizeElementRequest.Dx` and `Dy` keep the opposite
corner in place when the user resizes from the top or left handle.

## Web UI

The UI is plain HTML, CSS, and JavaScript in
`src/MauiDesigner.Surface/wwwroot/`:

- `index.html`: layout, toolbar, panels, tabs.
- `styles.css`: theme and responsive layout for narrow tool windows.
- `app.js`: state rendering, canvas, properties, events, animation preview,
  outline, and XAML.

The inspector tab order is Outline, Properties, Events and Animation, XAML.
The Events and Animation tab builds event rows from current event attributes,
remembered event names, control event lists (`CONTROL_EVENTS`), and command
descriptors. Empty rows stay visible so the user can clear or change a value,
with no placeholder text. Below the event rows, an Animation section comes
from the `ANIMATIONS` and `EASINGS` lists with empty defaults. Preview uses CSS
transitions on the canvas only. `BindingContext` and `Resources` are in the
common property catalog, so every control and the base page show them.
Every bindable property row shows both a value control and a Binding input.
Binding expressions are accepted for all property kinds. `Progress` accepts a
binding or a number from 0 to 1.

When the user drops a toolbox item on the canvas, the UI finds the nearest
multi-child container (skipping single-child containers that already have a
child) and sends the drop point to `/api/insert` as `x` and `y`.

## Open on XAML selection

Both hosts have a default-on setting to open the designer when a XAML file is
selected and a second default-on setting to open the plain XAML file first
(order is XAML then designer).

- Rider: `MauiDesignerSettings` stores `openDesignerOnXamlSelection` and
  `openPlainXamlFile` in `mauiDesigner.xml`. `MauiDesignerConfigurable` adds
  the **Settings > Tools > MAUI Designer** page. `MauiDesignerStartupActivity`
  listens for XAML editor selection changes, opens the plain XAML file first
  when enabled, then calls `OpenMauiDesignerAction.openDesigner`.
- Visual Studio: `MauiDesignerOptions` adds the **Tools > Options > MAUI
  Designer > General** page. `MauiDesignerPackage` listens to
  `IVsSelectionEvents`; on a XAML document selection it opens the plain XAML
  document first when enabled, then calls `ShowDesignerAsync`.

## Visual Studio extension notes

- `MauiDesignerPackage` uses
  `[ProvideToolWindow(typeof(MauiDesignerToolWindow), Style = VsDockStyle.Tabbed, Window = "DocumentWell")]`
  so the designer opens as a docked tab in the editor area.
- `MauiDesignerControl` hosts WebView2. It reuses one
  `CoreWebView2Environment` when the window unloads and loads again, so a
  closed and reopened tab starts the designer again. `Unloaded` disposes the
  surface process; the next open starts a new one.

## Rider plugin notes

- `MauiDesignerToolWindowFactory` creates the tool window and opens the active
  XAML file.
- `MauiDesignerPanel` hosts the JCEF browser and auto-loads selected XAML
  files. It swaps out the placeholder label when the browser is ready.
- `MauiDesignerEditorNotificationProvider` adds the **Preview** bar to MAUI
  XAML editors.
- `OpenMauiDesignerAction` reopens the tool window from **Tools**, the editor
  right-click menu, or **Preview**, and reloads the file from disk.
- `MauiDesignerServer` starts the surface process and restarts it on reload.

## Release check list

1. Run `dotnet test`.
2. Run `node --check src/MauiDesigner.Surface/wwwroot/app.js`.
3. Build the Rider ZIP and the VSIX.
4. Copy both packages to `dist/`.
5. Update version numbers and docs if needed.
6. Test in Rider and Visual Studio 2026.
7. Commit and push.
