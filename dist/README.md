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
f95e4806374d1693c09b31d5150b9bf050a87ae691558f36d95ebcb4b6280c5f  MauiDesigner.Rider-1.0.0.zip
65298f2d59223e3887961b8ef9760e4876e16fc5235fbc7987c92f67b8da5fa1  MauiDesigner.Vsix.vsix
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
