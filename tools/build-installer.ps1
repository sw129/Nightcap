<#
.SYNOPSIS
  Publishes Nightcap and builds the installer: dist\Nightcap-<version>-win-x64[-framework-dependent]-setup.exe
.PARAMETER SelfContained
  Bundle the .NET runtime into the exe (no runtime needed on the target PC, ~150 MB larger).
.NOTES
  Requires Inno Setup 6 (https://jrsoftware.org/isinfo.php, or: winget install JRSoftware.InnoSetup).
#>
param([switch]$SelfContained)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'Nightcap.csproj'
$variant = if ($SelfContained) { 'standalone' } else { 'framework-dependent' }
$publishDir = Join-Path $root "obj\installer\$variant"
$distDir = Join-Path $root 'dist'

function Find-Iscc {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    )
    foreach ($key in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
                     'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
                     'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1') {
        $loc = (Get-ItemProperty $key -ErrorAction SilentlyContinue).InstallLocation
        if ($loc) { $candidates += Join-Path $loc 'ISCC.exe' }
    }
    $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
}

$iscc = Find-Iscc
if (-not $iscc) {
    throw 'Inno Setup 6 (ISCC.exe) not found. Install it: winget install JRSoftware.InnoSetup'
}

$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { throw 'Version not found in Nightcap.csproj' }

$sc = if ($SelfContained) { 'true' } else { 'false' }
Write-Host "Publishing Nightcap $version (self-contained: $sc)..." -ForegroundColor Cyan
dotnet publish $project -c Release -r win-x64 --self-contained $sc `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o $publishDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host 'Building installer...' -ForegroundColor Cyan
& $iscc /Qp "/DAppVersion=$version" "/DSourceDir=$publishDir" "/DOutputDir=$distDir" `
    "/DSelfContained=$(if ($SelfContained) { '1' } else { '0' })" (Join-Path $root 'installer\Nightcap.iss')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$suffix = if ($SelfContained) { '' } else { '-framework-dependent' }
$out = Join-Path $distDir "Nightcap-$version-win-x64$suffix-setup.exe"
if (-not (Test-Path -LiteralPath $out -PathType Leaf)) { throw "Missing installer: $out" }
Write-Host "Done: $out" -ForegroundColor Green
