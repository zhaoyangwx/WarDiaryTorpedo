param([switch]$Archive, [switch]$ReleaseCopy)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
$version = ([xml](Get-Content -Raw -LiteralPath "$portRoot/Directory.Build.props")).Project.PropertyGroup.Version
if ($ReleaseCopy -and $Archive) { throw 'A release copy includes personal saves and cannot be archived here.' }

# Bundle a private runtime without downloading runtime packs or including an SDK.
# Existing player data in a package directory is never removed or overwritten.
$sdkRoot = Split-Path (Get-Command $dotnet).Source -Parent
if ($ReleaseCopy) {
    $destination = Join-Path $repoRoot "release/v$version"
    if (Test-Path -LiteralPath $destination) { throw "Release already exists: $destination" }
    $application = $destination
    Invoke-Dotnet publish "$portRoot/src/Torpedo.Desktop" -c Release --nologo --self-contained false '-p:AppHostRelativeDotNet=runtime' -o $application
} else {
    Invoke-Dotnet build "$portRoot/src/Torpedo.Desktop" -c Release --nologo
    $destination = Join-Path $portRoot 'dist/Torpedo.Pc'
    $application = Join-Path $destination 'app'
    New-Item -ItemType Directory -Force -Path $application | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $portRoot 'src/Torpedo.Desktop/bin/Release/net10.0-windows') -File |
        Copy-Item -Destination $application -Force
    foreach ($folder in @('audio', 'licenses', 'regions')) {
        Copy-Item -LiteralPath (Join-Path $portRoot "src/Torpedo.Desktop/bin/Release/net10.0-windows/$folder") -Destination $application -Recurse -Force
    }
}
$runtime = Join-Path $destination 'runtime'
New-Item -ItemType Directory -Force -Path $runtime, (Join-Path $destination 'prototype') | Out-Null
Copy-Item -LiteralPath (Join-Path $sdkRoot 'dotnet.exe') -Destination $runtime -Force
New-Item -ItemType Directory -Force -Path (Join-Path $runtime 'host/fxr'), (Join-Path $runtime 'shared') | Out-Null
Copy-Item -LiteralPath (Join-Path $sdkRoot 'host/fxr') -Destination (Join-Path $runtime 'host') -Recurse -Force
foreach ($framework in @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')) {
    $source = Join-Path $sdkRoot "shared/$framework"
    if (!(Test-Path -LiteralPath $source)) { throw "Runtime framework missing: $framework" }
    Copy-Item -LiteralPath $source -Destination (Join-Path $runtime 'shared') -Recurse -Force
}
foreach ($license in @('LICENSE.txt', 'ThirdPartyNotices.txt')) {
    $source = Join-Path $sdkRoot $license
    if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination $runtime -Force }
}
$original = @(Get-ChildItem -LiteralPath (Join-Path $repoRoot 'prototype') -Filter '*.jar' -File)
if ($original.Count -ne 1) { throw 'Expected one original prototype JAR.' }
Copy-Item -LiteralPath $original[0].FullName -Destination (Join-Path $destination 'prototype') -Force
if ($ReleaseCopy) {
    New-Item -ItemType Directory -Force -Path "$destination/pc-port/content" | Out-Null
    Copy-Item -LiteralPath "$portRoot/user-data" -Destination "$destination/pc-port" -Recurse -Force
    Copy-Item -LiteralPath "$portRoot/content/original" -Destination "$destination/pc-port/content" -Recurse -Force
    Copy-Item -LiteralPath "$portRoot/关卡编辑器说明.md" -Destination $destination
    Write-Output "Release with current player data: $destination"
    return
}
$launcher = @'
@echo off
setlocal
set "DOTNET_ROOT=%~dp0runtime"
set "DOTNET_MULTILEVEL_LOOKUP=0"
"%~dp0app\Torpedo.Desktop.exe" --root "%~dp0."
if errorlevel 1 pause
'@
Set-Content -LiteralPath (Join-Path $destination 'Start.cmd') -Value $launcher -Encoding Ascii
$instructions = @"
Torpedo PC $version - Windows x64 portable folder
Run Start.cmd. Keep app, runtime and prototype together.
No SDK or system-wide .NET installation is needed.
Original assets are imported locally at first launch.
Saves, boat profiles and settings live in pc-port/user-data.
To bring existing saves, copy your pc-port/user-data folder here.
This package has been compiled only; it has NOT been play-tested.
"@
Set-Content -LiteralPath (Join-Path $destination 'README.txt') -Value $instructions -Encoding Ascii
if ($Archive) {
    # Do not inadvertently distribute personal save files from a reused package.
    if (Test-Path -LiteralPath (Join-Path $destination 'pc-port/user-data')) { throw 'Package contains user data. Copy the clean app/runtime/prototype folders to a fresh directory before archiving.' }
    Compress-Archive -LiteralPath $application, $runtime, (Join-Path $destination 'prototype'), (Join-Path $destination 'Start.cmd'), (Join-Path $destination 'README.txt') -DestinationPath (Join-Path $portRoot "dist/Torpedo.Pc-$version-win-x64.zip") -Force
}
Write-Output "Portable package: $destination"





