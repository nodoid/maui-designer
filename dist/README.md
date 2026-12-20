# MAUI Designer Packages

This folder holds the ready-to-install MAUI Designer packages.

| File | IDE | Version |
| --- | --- | --- |
| `MauiDesigner.Rider-1.1.0.zip` | JetBrains Rider 2026.3 | 1.1.0 |
| `MauiDesigner.Vsix.vsix` | Visual Studio 2026 (18.12 or later) | 1.1.0 |

## Install the Rider plugin

```bash
./installers/install-rider.sh
```

Or in Rider: **Settings > Plugins > Install Plugin from Disk** and select
`dist/MauiDesigner.Rider-1.1.0.zip`. Restart Rider after the install.

## Install the Visual Studio 2026 extension

Close Visual Studio, then run in PowerShell:

```powershell
.\installers\install-vs2026.ps1
```

Or double-click `dist/MauiDesigner.Vsix.vsix`.

## Checksums

```text
cdde1ee86fb6c33255dc3322ed4b9366af30848ef911278078252b5496c0c3a7  MauiDesigner.Rider-1.1.0.zip
c4675faf26591d21775ee3bdfa606a9c3fba73df450c8d7561cd4ee2723b8ffe  MauiDesigner.Vsix.vsix
```

Run these commands on macOS or Linux to check the packages:

```bash
shasum -a 256 dist/MauiDesigner.Rider-1.1.0.zip dist/MauiDesigner.Vsix.vsix
```

On Windows, use `Get-FileHash` in PowerShell:

```powershell
Get-FileHash dist/MauiDesigner.Rider-1.1.0.zip, dist/MauiDesigner.Vsix.vsix
```

See [../docs/USER-GUIDE.md](../docs/USER-GUIDE.md) for full instructions.
