# Build the Visual Studio 2026 extension and copy the VSIX into dist/.
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

Write-Host 'Publishing the designer surface...'
dotnet publish (Join-Path $root 'src\MauiDesigner.Surface\MauiDesigner.Surface.csproj') -c $Configuration -o (Join-Path $root 'src\MauiDesigner.Vsix\surface')
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

$msbuild = $null
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (Test-Path $vswhere) {
    $installPath = & $vswhere -version '[18.0,19.0)' -property installationPath -latest | Select-Object -First 1
    if ($installPath) {
        $candidate = Join-Path $installPath 'MSBuild\Current\Bin\MSBuild.exe'
        if (Test-Path $candidate) { $msbuild = $candidate }
    }
}
if (-not $msbuild) {
    $msbuild = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe'
}
if (-not (Test-Path $msbuild)) {
    throw "MSBuild.exe was not found. Install Visual Studio 2026 with the .NET desktop development workload."
}

$project = Join-Path $root 'src\MauiDesigner.Vsix\MauiDesigner.Vsix.csproj'
& $msbuild $project /t:Restore /p:Configuration=$Configuration /v:m /nologo
if ($LASTEXITCODE -ne 0) { throw 'MSBuild restore failed.' }
& $msbuild $project /t:Rebuild /p:Configuration=$Configuration /v:m /nologo
if ($LASTEXITCODE -ne 0) { throw 'MSBuild build failed.' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$vsix = Join-Path $root "src\MauiDesigner.Vsix\bin\$Configuration\net472\MauiDesigner.Vsix.vsix"
Copy-Item $vsix (Join-Path $dist 'MauiDesigner.Vsix.vsix') -Force
Write-Host 'Built dist\MauiDesigner.Vsix.vsix'
