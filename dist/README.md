# MAUI Designer Packages

This folder holds the ready-to-install MAUI Designer packages.

| File | IDE | Version |
| --- | --- | --- |
| `MauiDesigner.Rider-1.0.0.zip` | JetBrains Rider 2026.3 | 1.0.0 |
| `MauiDesigner.Vsix.vsix` | Visual Studio 2026 (18.12 or later) | 1.0.3 |

## Install the Rider plugin

```bash
./installers/install-rider.sh
```

Or in Rider: **Settings > Plugins > Install Plugin from Disk** and select
`dist/MauiDesigner.Rider-1.0.0.zip`. Restart Rider after the install.

## Install the Visual Studio 2026 extension

Close Visual Studio, then run in PowerShell:

```powershell
.\installers\install-vs2026.ps1
```

Or double-click `dist/MauiDesigner.Vsix.vsix`.

## Checksums

```text
3f84b8ca6e9576e143526694c39fe74a3487546a1c4b28d233e9befbfca9927f  MauiDesigner.Rider-1.0.0.zip
33f713099ff4d03d0712bc17b9e7638d235dddc28ada9205fd138d2e80c5e6cc  MauiDesigner.Vsix.vsix
```

Run these commands on macOS or Linux to check the packages:

```bash
shasum -a 256 dist/MauiDesigner.Rider-1.0.0.zip dist/MauiDesigner.Vsix.vsix
```

On Windows, use `Get-FileHash` in PowerShell:

```powershell
Get-FileHash dist/MauiDesigner.Rider-1.0.0.zip, dist/MauiDesigner.Vsix.vsix
```

See [../docs/USER-GUIDE.md](../docs/USER-GUIDE.md) for full instructions.
