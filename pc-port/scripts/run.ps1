$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/common.ps1"
Invoke-Dotnet build "$portRoot/src/Torpedo.Desktop" -c Release --nologo
$appDll = Join-Path $portRoot 'src/Torpedo.Desktop/bin/Release/net10.0-windows/Torpedo.Desktop.dll'
& $dotnet $appDll --root $repoRoot @args
if ($LASTEXITCODE -ne 0) { throw "Game exited with code $LASTEXITCODE" }
