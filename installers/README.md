# Installers

The `dist/` folder holds the ready-to-install packages:

- `MauiDesigner.Rider-1.0.0.zip` — JetBrains Rider plugin.
- `MauiDesigner.Vsix.vsix` — Visual Studio 2026 extension (version 1.0.1).

## Install in Rider (macOS or Linux)

```bash
./installers/install-rider.sh
```

The script extracts the plugin into the newest `Rider*` settings folder under
`~/Library/Application Support/JetBrains` (macOS) or
`~/.local/share/JetBrains` (Linux). Restart Rider after the install.

You can also use Rider: **Settings > Plugins > Install Plugin from Disk** and
select `dist/MauiDesigner.Rider-1.0.0.zip`.

## Install in Visual Studio 2026 (Windows)

Close Visual Studio 2026 first. Then run in PowerShell:

```powershell
.\installers\install-vs2026.ps1
```

You can also double-click `dist/MauiDesigner.Vsix.vsix` and use the Visual
Studio Installer window.

## Rebuild the packages

- Rider plugin: `./installers/build-rider.sh` (needs the .NET 11 SDK and Rider).
- Visual Studio extension: `.\installers\build-vsix.ps1` (needs Windows, the
  .NET 11 SDK, and Visual Studio 2026 with MSBuild).
