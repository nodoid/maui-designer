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
a51812f266eff157cc3cd5df8d43678b03000e3e24238b77ff91a30cacace64a  MauiDesigner.Rider-1.0.0.zip
74f2f051a08dc56048178e82a841407746be68edfa806995983d92646690ee26  MauiDesigner.Vsix.vsix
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
