# Install the MAUI Designer extension into Visual Studio 2026.
param(
    [string]$VsixPath = (Join-Path $PSScriptRoot '..\dist\MauiDesigner.Vsix.vsix'),
    [switch]$Passive
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $VsixPath)) {
    throw "VSIX package not found: $VsixPath. Build it first with installers\build-vsix.ps1."
}

$blockers = Get-Process devenv, MSBuild -ErrorAction SilentlyContinue
if ($blockers) {
    $names = ($blockers | Select-Object -ExpandProperty ProcessName -Unique) -join ', '
    throw "Close Visual Studio and wait for MSBuild to finish before installing. Running: $names"
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$installPath = $null
if (Test-Path $vswhere) {
    $installPath = & $vswhere -version '[18.0,19.0)' -property installationPath -latest | Select-Object -First 1
}

if (-not $installPath) {
    $installPath = 'C:\Program Files\Microsoft Visual Studio\18\Community'
}

$installer = Join-Path $installPath 'Common7\IDE\VSIXInstaller.exe'
if (-not (Test-Path $installer)) {
    throw "VSIXInstaller.exe was not found under $installPath."
}

$mode = if ($Passive) { '/passive' } else { '/quiet' }
$fullPath = (Resolve-Path $VsixPath).Path
Write-Host "Installing $fullPath"
$process = Start-Process -FilePath $installer -ArgumentList $mode, $fullPath -Wait -PassThru
if ($process.ExitCode -ne 0) {
    throw "VSIXInstaller failed with exit code $($process.ExitCode)."
}

Write-Host 'Installed MAUI Designer into Visual Studio 2026.'
Write-Host 'Start Visual Studio, open a MAUI XAML file, then use Tools > MAUI Designer > Open MAUI Designer.'
